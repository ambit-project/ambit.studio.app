namespace Studio.Billing.Tests.Payments;

[Collection("billing")]
public sealed class PaymentsTests(TestDatabase database) : IAsyncLifetime
{
    private Accountant _ola = null!;
    private Guid _client;

    public async ValueTask InitializeAsync()
    {
        _ola = await Accountant.StartAsync(database);
        _client = await _ola.AddClientAsync("DE");
    }

    public ValueTask DisposeAsync() => _ola.DisposeAsync();

    [Fact]
    public async Task PaymentsCoverTheOldestInvoicesAndTheRestWaits()
    {
        await _ola.AddInvoiceAsync(_client, 100m);
        await _ola.AddInvoiceAsync(_client, 50m);
        var payment = await _ola.PayAsync(_client, 120m);
        Assert.Equal(["settled 100.00", "issued 20.00"], await PaidAsync());

        await _ola.PayAsync(_client, 60m);
        Assert.Equal(["settled 100.00", "settled 50.00"], await PaidAsync());
        Assert.Equal(["PLN 0.00 0.00 30.00"], await ReceivablesAsync());

        // The next invoice takes what was left.
        await _ola.AddInvoiceAsync(_client, 40m);
        Assert.Equal(["settled 100.00", "settled 50.00", "issued 30.00"], await PaidAsync());

        await WithdrawAsync(payment);
        Assert.Equal(["issued 60.00", "issued 0", "issued 0"], await PaidAsync());
        await _ola.Billing.AssertCallRefusedAsync(
            "U1942",
            null,
            "billing_app.payment_withdraw",
            new
            {
                id = payment,
                reason = "Again",
                row_version = 1L,
            }
        );
    }

    [Fact]
    public async Task ACorrectionLeavesMoreForTheNextInvoice()
    {
        var invoice = await _ola.AddInvoiceAsync(_client, 100m);
        await _ola.AddInvoiceAsync(_client, 50m);
        await _ola.PayAsync(_client, 100m);

        var correction = await _ola.CorrectAsync(invoice);
        await _ola.ChangePriceAsync(correction, 70m);
        await _ola.IssueAsync(correction);

        Assert.Equal(["settled 70.00", "issued 30.00"], await PaidAsync());
    }

    [Fact]
    public async Task CurrenciesAreNeverMixed()
    {
        await _ola.AddInvoiceAsync(_client, 100m);
        await _ola.PayAsync(_client, 100m, "EUR");
        Assert.Equal(["issued 0"], await PaidAsync());
        Assert.Equal(["EUR 0 0 100.00", "PLN 100.00 100.00 0"], await ReceivablesAsync());
    }

    /// <summary>The dates are written straight into the tables, because an issued invoice cannot be moved.</summary>
    [Fact]
    public async Task ReceivablesSayHowLongEachDayInThePast()
    {
        (string Due, int Net)[] invoices =
        [
            ("2026-05-31", 1),
            ("2026-06-01", 10),
            ("2026-06-30", 100),
            ("2026-07-01", 1_000),
            ("2026-07-30", 10_000),
            ("2026-07-31", 100_000),
            ("2026-08-29", 1_000_000),
            ("2026-08-30", 10_000_000),
        ];
        foreach (var (due, net) in invoices)
        {
            await _ola.Admin.ExecuteAsync(
                """
                insert into billing.invoices (client_id, currency_code, net, number, issued_on, due_on, issued_by, buyer_name, seller_name, created_by)
                values (@client, 'PLN', @net, right(uuidv7()::text, 20), '2026-05-02', @due::date, @client, 'Oak', 'Studio', @client)
                """,
                new
                {
                    client = _client,
                    net,
                    due,
                }
            );
        }
        await _ola.Admin.ExecuteAsync(
            """
            insert into billing.payments (client_id, received_on, amount, currency_code, created_by)
            values (@client, '2026-08-31', 1, 'PLN', @client)
            """,
            new { client = _client }
        );

        Assert.Equal("10000000.00 1100000.00 11000.00 110.00 1.00", await OnAsync("2026-08-30"));
        // The day after, the payment has covered the oldest, and one more is late.
        Assert.Equal("0 11000000.00 110000.00 1100.00 10.00", await OnAsync("2026-08-31"));
        Assert.Empty(await RowsAsync("2026-05-01"));

        async Task<string> OnAsync(string day) => Assert.Single(await RowsAsync(day));
        Task<List<string>> RowsAsync(string day) =>
            _ola.Billing.RowsAsync<string>(
                """
                select concat_ws(' ', not_due, days_30, days_60, days_90, older)
                from billing_app.receivables(@day::date) where client_id = @client
                """,
                new { day, client = _client }
            );
    }

    [Fact]
    public async Task TheStatementEndsWithWhatReceivablesSay()
    {
        var invoice = await _ola.AddInvoiceAsync(_client, 100m);
        await _ola.PayAsync(_client, 30m, daysAgo: 3);
        await WithdrawAsync(await _ola.PayAsync(_client, 5m));
        await _ola.PayAsync(_client, 45m);
        var correction = await _ola.CorrectAsync(invoice);
        await _ola.ChangePriceAsync(correction, 90m);
        await _ola.IssueAsync(correction);

        Assert.Equal(
            ["payment -30.00", "invoice 70.00", "correction 60.00", "payment 15.00"],
            await _ola.Billing.RowsAsync<string>(
                "select kind || ' ' || balance from billing_app.client_statement(@client, 'PLN')",
                new { client = _client }
            )
        );
        Assert.Equal(["PLN 15.00 15.00 0"], await ReceivablesAsync());
    }

    [Theory]
    [InlineData("10")]
    [InlineData("100")]
    [InlineData("100.01")]
    [InlineData("149.5")]
    [InlineData("400")]
    public async Task ThePreviewSaysWhatThePaymentThenDoes(string text)
    {
        var amount = decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
        // Issued later, due earlier.
        await _ola.AddInvoiceAsync(_client, 70m);
        await _ola.Billing.CallAsync(
            "billing_app.client_payment_days_set",
            new { client_id = _client, payment_days = 3 }
        );
        await _ola.AddInvoiceAsync(_client, 100m);
        await _ola.AddInvoiceAsync(_client, 50m);
        await _ola.AddInvoiceAsync(_client, 30m, "EUR");
        await _ola.PayAsync(_client, 20m);
        var before = await SumPaidAsync();
        var preview = await _ola.Billing.OneAsync<string>(
            """
            select string_agg(number || ' ' || trim_scale(covers), ', ' order by number)
            from billing_app.payment_preview(@client, 'PLN', @amount)
            """,
            new { client = _client, amount }
        );

        await _ola.Admin.ExecuteAsync(
            "create temporary table earlier as select id, paid from billing_app.invoices where client_id = @client",
            new { client = _client }
        );
        await _ola.PayAsync(_client, amount);

        Assert.NotEqual(before, await SumPaidAsync());
        Assert.Equal(
            preview,
            await _ola.Admin.OneAsync<string>(
                """
                select string_agg(i.number || ' ' || trim_scale(i.paid - e.paid), ', ' order by i.number)
                from billing_app.invoices i join earlier e using (id) where i.paid > e.paid
                """
            )
        );
    }

    private Task<decimal> SumPaidAsync() =>
        _ola.Billing.OneAsync<decimal>(
            "select sum(paid) from billing_app.invoices where client_id = @client",
            new { client = _client }
        );

    [Fact]
    public async Task TheListAndItsCountFindTheSame()
    {
        var name = $"50% {_client}";
        await _ola.ChangeClientAsync(_client, 2, name, "DE");
        await WithdrawAsync(await _ola.PayAsync(_client, 10m));
        await _ola.PayAsync(_client, 20m);

        Assert.Equal(2, await CountAsync("p_q => @name", new { name }));
        Assert.Equal(1, await CountAsync("p_q => @client::text, p_status => 'received'", new { client = _client }));
        Assert.Equal(1, await CountAsync("p_q => @client::text, p_status => 'withdrawn'", new { client = _client }));
        Assert.Equal(0, await CountAsync("p_q => @phrase", new { phrase = $"5%{_client}" }));

        Task<long> CountAsync(string filter, object? arguments = null) =>
            _ola.Billing.OneAsync<long>($"select total from billing_app.payments_count({filter})", arguments);
    }

    [Theory]
    [InlineData("U1075", "received_on", 1, 1, "PLN")]
    [InlineData("U1076", "amount", 0, 0, "PLN")]
    [InlineData("U1076", "amount", 0, 0.001, "PLN")]
    [InlineData("U1025", "currency_code", 0, 1, "GBP")]
    public async Task APaymentNeedsProperValues(
        string code,
        string column,
        int inDays,
        decimal amount,
        string currency
    ) =>
        await _ola.Billing.AssertCallRefusedAsync(
            code,
            column,
            "billing_app.payment_add",
            new
            {
                client_id = _client,
                received_on = (await _ola.TodayAsync()).AddDays(inDays),
                amount,
                currency_code = currency,
            },
            "id"
        );

    private async Task WithdrawAsync(Guid payment) =>
        await _ola.Billing.ChangeAsync(
            "billing_app.payment_withdraw",
            new
            {
                id = payment,
                reason = "A mistake",
                row_version = await _ola.Billing.OneAsync<long>(
                    "select row_version from billing_app.payments where id = @payment",
                    new { payment }
                ),
            }
        );

    private Task<List<string>> PaidAsync() =>
        _ola.Billing.RowsAsync<string>(
            "select status || ' ' || paid from billing_app.invoices where client_id = @client and kind = 'invoice' order by id",
            new { client = _client }
        );

    /// <summary>What is not late yet, all of it, and what was paid too much.</summary>
    private Task<List<string>> ReceivablesAsync() =>
        _ola.Billing.RowsAsync<string>(
            """
            select concat_ws(' ', currency_code, not_due, total, overpaid) from billing_app.receivables()
            where client_id = @client order by currency_code
            """,
            new { client = _client }
        );
}
