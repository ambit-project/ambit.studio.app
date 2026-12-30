namespace Studio.Billing.Tests.Invoices;

[Collection("billing")]
public sealed class DraftsTests(TestDatabase database) : IAsyncLifetime
{
    private Accountant _ola = null!;
    private Guid _client;

    public async ValueTask InitializeAsync()
    {
        _ola = await Accountant.StartAsync(database);
        _client = await _ola.AddClientAsync();
    }

    public ValueTask DisposeAsync() => _ola.DisposeAsync();

    [Fact]
    public async Task EachCurrencyHasItsDraftAndNothingIsTakenTwice()
    {
        await _ola.AddChargeAsync(_client, 100m);
        await _ola.AddChargeAsync(_client, 50m);
        await _ola.AddChargeAsync(_client, 10m, "EUR");

        Assert.Equal(2, await _ola.PrepareAsync(_client));
        Assert.Equal(0, await _ola.PrepareAsync(_client));

        Assert.Equal(
            ["invoice draft EUR 10.00 2.30 12.30", "invoice draft PLN 150.00 34.50 184.50"],
            (await _ola.InvoicesAsync(_client)).Order()
        );
    }

    [Fact]
    public async Task ABuyerAbroadAccountsForVatThemselves()
    {
        var abroad = await _ola.AddClientAsync("DE");
        await _ola.AddDraftAsync(abroad, 100m);
        Assert.Equal(["invoice draft PLN 100.00 0.00 100.00"], await _ola.InvoicesAsync(abroad));
    }

    [Fact]
    public async Task OnlyWhatWasChargedUntilTheDayInPoland()
    {
        // Half past midnight in Poland, but still the day before in UTC.
        await _ola.AddChargeAsync(_client, 1m, chargedAt: "'2026-07-31 22:30Z'");
        await _ola.AddChargeAsync(_client, 2m, chargedAt: "'2026-07-31 21:30Z'", period: "'[2026-07-01,2026-08-01)'");

        await _ola.Billing.CallAsync(
            "billing_app.drafts_prepare",
            ("drafts_count", null),
            ("until", new DateOnly(2026, 7, 31)),
            ("client_id", _client)
        );

        Assert.Equal(
            "Hosting, 1 Jul 2026 - 31 Jul 2026",
            await _ola.Billing.OneAsync(
                $"""
                select l.description from billing_app.invoice_lines l
                join billing_app.invoices i on i.id = l.invoice_id where i.client_id = '{_client}'
                """
            )
        );
    }

    [Fact]
    public async Task TwoPeopleAtOnceDoNotMakeTheSameDrafts()
    {
        await _ola.AddChargeAsync(_client, 100m);
        await using var other = await _ola.OpenAnotherAsync();
        await using var first = await _ola.Billing.BeginTransactionAsync(TestContext.Current.CancellationToken);
        Assert.Equal(1, await _ola.PrepareAsync(_client));

        var second = _ola.PrepareAsync(_client, other);
        await Task.Delay(300, TestContext.Current.CancellationToken);
        Assert.False(second.IsCompleted);
        await first.CommitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(0, await second);
    }

    [Fact]
    public async Task ARemovedLineAndADeletedDraftGiveTheirChargesBack()
    {
        var draft = await _ola.AddDraftAsync(_client, 100m);
        var line = await _ola.LineAsync(draft, 0);
        await _ola.Billing.CallAsync("billing_app.draft_line_remove", line[0], line[5]);
        Assert.Equal(["invoice draft PLN 0.00 0.00 0.00"], await _ola.InvoicesAsync(_client));
        await RefusedAsync("U1934", null, "invoice_issue", draft, ("number", null));
        await DeleteAsync(draft);

        var again = await _ola.AddDraftAsync(_client, 5m);
        Assert.Equal(["invoice draft PLN 105.00 24.15 129.15"], await _ola.InvoicesAsync(_client));
        await DeleteAsync(again);
        Assert.Equal(1, await _ola.PrepareAsync(_client));

        async Task DeleteAsync(Guid id) =>
            await _ola.Billing.CallAsync(
                "billing_app.draft_delete",
                ("id", id),
                ("row_version", await _ola.VersionAsync(id))
            );
    }

    /// <summary>In each line it would be 0.08, so 0.24 together.</summary>
    [Fact]
    public async Task VatIsRoundedOnceForTheWholeRate()
    {
        for (var i = 0; i < 3; i++)
        {
            await _ola.AddChargeAsync(_client, 0.33m);
        }
        var draft = await _ola.AddDraftAsync(_client, 0.01m);
        await AddLineAsync(draft, "Book", 2.5m, 10m, "5");

        Assert.Equal(["invoice draft PLN 26.00 1.48 27.48"], await _ola.InvoicesAsync(_client));
        Assert.Equal(
            ["23 1.00 0.23", "5 25.00 1.25"],
            await _ola.Billing.RowsAsync(
                $"select concat_ws(' ', vat_code, net, vat) from billing_app.invoice_vat where invoice_id = '{draft}' order by position"
            )
        );
    }

    [Fact]
    public async Task ALineNeedsProperValues()
    {
        var draft = await _ola.AddDraftAsync(_client, 1m);
        await LineRefusedAsync("U1001", "description", " ", 1m, 1m, "23");
        await LineRefusedAsync("U1071", "quantity", "Work", -1m, 1m, "23");
        await LineRefusedAsync("U1071", "quantity", "Work", 0.0001m, 1m, "23");
        await LineRefusedAsync("U1072", "unit_price", "Work", 1m, -0.01m, "23");
        await LineRefusedAsync("U1073", "vat_code", "Work", 1m, 1m, "22");

        async Task LineRefusedAsync(
            string code,
            string column,
            string text,
            decimal quantity,
            decimal price,
            string vat
        ) =>
            await _ola.Billing.AssertCallRefusedAsync(
                code,
                column,
                "billing_app.draft_line_add",
                ("invoice_id", draft),
                ("description", text),
                ("quantity", quantity),
                ("unit_price", price),
                ("vat_code", vat),
                ("row_version", await _ola.VersionAsync(draft)),
                ("id", null)
            );
    }

    /// <summary>Also when the sums stay the same, because the lines are different.</summary>
    [Fact]
    public async Task AChangeOfALineIsAChangeOfTheInvoice()
    {
        var draft = await _ola.AddDraftAsync(_client, 10m);
        var seen = await _ola.VersionAsync(draft);
        await _ola.ChangePriceAsync(draft, 5m, 2);

        await _ola.Billing.AssertCallRefusedAsync(
            "U1901",
            null,
            "billing_app.invoice_issue",
            ("id", draft),
            ("row_version", seen),
            ("number", null)
        );
    }

    [Fact]
    public async Task ASkippedChargeWaitsAgainWhenItIsRestored()
    {
        var charge = await _ola.AddChargeAsync(_client, 10m);
        (string, object?)[] skip = [("id", charge), ("reason", "A gift")];
        await _ola.Billing.CallAsync("billing_app.charge_skip", skip);
        Assert.Equal(0, await _ola.PrepareAsync(_client));
        await _ola.Billing.AssertCallRefusedAsync("U1940", null, "billing_app.charge_skip", skip);

        await _ola.Billing.CallAsync("billing_app.charge_restore", ("id", charge));
        await _ola.Billing.AssertCallRefusedAsync("U1941", null, "billing_app.charge_restore", ("id", charge));
        Assert.Equal(1, await _ola.PrepareAsync(_client));
        await _ola.Billing.AssertCallRefusedAsync("U1940", null, "billing_app.charge_skip", skip);
    }

    [Fact]
    public async Task WhoOnlyLooksChangesNothing()
    {
        await using var manager = await Accountant.StartAsync(database, "sales_manager");
        await manager.AddChargeAsync(_client, 10m);
        var error = await Assert.ThrowsAsync<Npgsql.PostgresException>(() => manager.PrepareAsync(_client));
        Assert.Equal("U1300", error.SqlState);
    }

    private async Task AddLineAsync(Guid draft, string text, decimal quantity, decimal price, string vat) =>
        await _ola.Billing.CallAsync(
            "billing_app.draft_line_add",
            ("invoice_id", draft),
            ("description", text),
            ("quantity", quantity),
            ("unit_price", price),
            ("vat_code", vat),
            ("row_version", await _ola.VersionAsync(draft)),
            ("id", null)
        );

    private async Task RefusedAsync(
        string code,
        string? column,
        string procedure,
        Guid id,
        params (string, object?)[] more
    ) =>
        await _ola.Billing.AssertCallRefusedAsync(
            code,
            column,
            $"billing_app.{procedure}",
            [("id", id), ("row_version", await _ola.VersionAsync(id)), .. more]
        );
}
