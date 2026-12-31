using System.Globalization;
using Npgsql;

namespace Studio.Billing.Tests.Invoices;

[Collection("billing")]
public sealed class IssuingTests(TestDatabase database) : IAsyncLifetime
{
    private Accountant _ola = null!;
    private Guid _client;

    public async ValueTask InitializeAsync()
    {
        _ola = await Accountant.StartAsync(database);
        _client = await _ola.AddClientAsync();
    }

    public ValueTask DisposeAsync() => _ola.DisposeAsync();

    /// <summary>The second waits. When the first gives up, its number is not lost.</summary>
    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 1)]
    public async Task NumbersHaveNoGapsWhenTwoPeopleIssue(bool firstSucceeds, int secondIsAfter)
    {
        var token = TestContext.Current.CancellationToken;
        var last = Number(await _ola.IssueAsync(await _ola.AddDraftAsync(_client, 1m)));
        var (one, two) = (
            await _ola.AddDraftAsync(_client, 2m),
            await _ola.AddDraftAsync(await _ola.AddClientAsync(), 3m)
        );
        await using var other = await _ola.OpenAnotherAsync();
        await using var transaction = await _ola.Billing.BeginTransactionAsync(token);
        Assert.Equal(last + 1, Number(await _ola.IssueAsync(one)));

        var second = _ola.IssueAsync(two, other);
        await Task.Delay(300, token);
        Assert.False(second.IsCompleted);
        await (firstSucceeds ? transaction.CommitAsync(token) : transaction.RollbackAsync(token));

        Assert.Equal(last + secondIsAfter, Number(await second));

        static int Number(string number) => int.Parse(number.Split('/')[2], CultureInfo.InvariantCulture);
    }

    /// <summary>In a transaction that is not saved, because the counter is one for all tests.</summary>
    [Fact]
    public async Task DatesNeverGoBackAndEachYearCountsFromOne()
    {
        var token = TestContext.Current.CancellationToken;
        var (one, two) = (
            await _ola.AddDraftAsync(_client, 1m),
            await _ola.AddDraftAsync(await _ola.AddClientAsync(), 2m)
        );
        await using var transaction = await _ola.Admin.BeginTransactionAsync(token);
        await _ola.Admin.ExecuteAsync(
            """
            insert into billing.invoice_numbers values ('FV', 2024, 9999, '2024-12-30')
            on conflict (series) do update set year = 2024, last_number = 9999, last_issued_on = '2024-12-30'
            """
        );

        await transaction.SaveAsync("before", token);
        await RefusedAsync("U1932", new DateOnly(2024, 12, 29));
        await transaction.RollbackAsync("before", token);
        Assert.Equal("FV/2024/10000", await _ola.IssueAsync(one, _ola.Admin, new DateOnly(2024, 12, 30)));
        Assert.Equal("FV/2025/0001", await _ola.IssueAsync(two, _ola.Admin, new DateOnly(2025, 1, 2)));
        Assert.Equal(
            new DateOnly(2025, 1, 16),
            await _ola.Admin.OneAsync<DateOnly>("select due_on from billing_app.invoices where id = @two", new { two })
        );

        async Task RefusedAsync(string code, DateOnly on) =>
            Assert.Equal(
                code,
                (await Assert.ThrowsAsync<PostgresException>(() => _ola.IssueAsync(one, _ola.Admin, on))).SqlState
            );
    }

    [Fact]
    public async Task WhatCannotBeIssued()
    {
        var token = TestContext.Current.CancellationToken;
        var draft = await _ola.AddDraftAsync(_client, 1m);
        await RefusedAsync("U1074", _ola.Billing, (await _ola.TodayAsync()).AddDays(1));

        await using (await _ola.Admin.BeginTransactionAsync(token))
        {
            await _ola.Admin.ExecuteAsync("delete from billing.sellers");
            await RefusedAsync("U1937", _ola.Admin);
        }

        await _ola.ChangePriceAsync(draft, 0m);
        await RefusedAsync("U1935", _ola.Billing);

        async Task RefusedAsync(string code, NpgsqlConnection connection, DateOnly? on = null) =>
            Assert.Equal(
                code,
                (await Assert.ThrowsAsync<PostgresException>(() => _ola.IssueAsync(draft, connection, on))).SqlState
            );
    }

    /// <summary>Even for the superuser, so a mistake in a procedure cannot do it either.</summary>
    [Fact]
    public async Task NobodyChangesAnIssuedInvoice()
    {
        var draft = await _ola.AddDraftAsync(await _ola.AddClientAsync(), 1m);
        var invoice = await _ola.AddInvoiceAsync(_client, 100m);
        string[] attempts =
        [
            "update billing.invoices set net = 1 where id = @invoice",
            "update billing.invoices set number = null where id = @invoice",
            "delete from billing.invoices where id = @invoice",
            "update billing.invoice_lines set description = 'x' where invoice_id = @invoice",
            "delete from billing.invoice_lines where invoice_id = @invoice",
            "update billing.invoice_lines set invoice_id = @invoice, position = 9 where invoice_id = @draft",
            "insert into billing.invoice_vat values (@invoice, '8', 1, 1)",
            "truncate billing.invoices cascade",
            "truncate billing.invoice_lines cascade",
        ];
        foreach (var attempt in attempts)
        {
            var error = await Assert.ThrowsAsync<PostgresException>(() =>
                _ola.Admin.ExecuteAsync(attempt, new { invoice, draft })
            );
            Assert.True(error.SqlState == "U1931", $"{attempt}: {error.MessageText}");
        }
        await _ola.Billing.AssertCallRefusedAsync(
            "U1931",
            null,
            "billing_app.draft_delete",
            new { id = invoice, row_version = await _ola.VersionAsync(invoice) }
        );
    }

    [Fact]
    public async Task AnOldInvoiceKeepsTheOldBuyerAndTime()
    {
        await SetDaysAsync(30);
        var invoice = await _ola.AddInvoiceAsync(_client, 100m);
        await _ola.ChangeClientAsync(_client, 2, "New name");
        await SetDaysAsync(7);
        var draft = await _ola.AddDraftAsync(_client, 1m);

        Assert.Equal("Oak 30", await PartiesAsync(invoice));
        Assert.Equal("New name", await PartiesAsync(draft));
        // The correction is for the buyer of its invoice.
        var correction = await _ola.CorrectAsync(invoice);
        await _ola.ChangePriceAsync(correction, 90m);
        await _ola.IssueAsync(correction);
        Assert.Equal("Oak", await PartiesAsync(correction));

        Task<string> PartiesAsync(Guid id) =>
            _ola.Billing.OneAsync<string>(
                """
                select concat_ws(' ', p.buyer_name, i.due_on - i.issued_on)
                from billing_app.invoice_parties p join billing_app.invoices i on i.id = p.id where p.id = @id
                """,
                new { id }
            );
        Task SetDaysAsync(int days) =>
            _ola.Billing.CallAsync(
                "billing_app.client_payment_days_set",
                new { client_id = _client, payment_days = days }
            );
    }

    [Fact]
    public async Task IssuingIsInTheHistory()
    {
        var invoice = await _ola.AddInvoiceAsync(_client, 100m);
        Assert.Equal(
            "due_on issued_on number",
            await _ola.Admin.OneAsync<string>(
                """
                select string_agg(k, ' ' order by k) from (
                    select after from audit.change_log where row_id = @invoice order by id desc limit 1) h, jsonb_object_keys(h.after) k
                """,
                new { invoice }
            )
        );
    }
}
