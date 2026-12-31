namespace Studio.Billing.Tests.Invoices;

[Collection("billing")]
public sealed class CorrectionsTests(TestDatabase database) : IAsyncLifetime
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
    public async Task EachCorrectionBeginsWhereTheLastOneEnded()
    {
        var invoice = await _ola.AddInvoiceAsync(_client, 100m);
        await CorrectToAsync(invoice, 80m);
        await CorrectToAsync(invoice, 90m);
        // The form begins with what is right now, not with what was on the invoice.
        var next = await _ola.CorrectAsync(invoice);
        Assert.Equal(
            "90.0000 0.00",
            await _ola.Billing.OneAsync<string>(
                "select unit_price || ' ' || net from billing_app.invoice_lines where invoice_id = @next",
                new { next }
            )
        );
        await _ola.Billing.CallAsync(
            "billing_app.draft_delete",
            new { id = next, row_version = await _ola.VersionAsync(next) }
        );
        await CorrectToAsync(invoice, 0m);

        Assert.Equal(
            [
                "invoice settled PLN 100.00 23.00 123.00 0.00",
                "correction issued PLN -20.00 -4.60 -24.60",
                "correction issued PLN 10.00 2.30 12.30",
                "correction issued PLN -90.00 -20.70 -110.70",
            ],
            await _ola.InvoicesAsync(_client)
        );
        Assert.Equal(
            "0.00 0.00",
            await _ola.Billing.OneAsync<string>(
                "select concat_ws(' ', gross_after_corrections, unpaid) from billing_app.invoices where id = @invoice",
                new { invoice }
            )
        );
    }

    /// <summary>
    /// VAT of 0.02 is zero and of 0.03 is 0.01. Counted from the difference of 0.01 alone it would be zero, and the invoice
    /// would not say the same as if it had been right from the beginning.
    /// </summary>
    [Fact]
    public async Task AfterACorrectionVatIsAsIfItWasRightFromTheBeginning()
    {
        var invoice = await _ola.AddInvoiceAsync(_client, 0.02m);
        await CorrectToAsync(invoice, 0.03m);
        Assert.Equal(
            ["invoice issued PLN 0.02 0.00 0.02 0", "correction issued PLN 0.01 0.01 0.02"],
            await _ola.InvoicesAsync(_client)
        );
    }

    [Fact]
    public async Task ACorrectionChangesOnlyQuantityAndPrice()
    {
        var invoice = await _ola.AddInvoiceAsync(_client, 100m);
        var correction = await _ola.CorrectAsync(invoice);

        var line = await _ola.LineAsync(correction, 50m);
        line["description"] = "Something else";
        var version = await _ola.VersionAsync(correction);
        await _ola.Billing.AssertCallRefusedAsync("U1933", null, "billing_app.draft_line_change", line);
        await _ola.Billing.AssertCallRefusedAsync(
            "U1933",
            null,
            "billing_app.draft_line_remove",
            new { id = await _ola.LineIdAsync(correction), row_version = version }
        );
        // Nothing is different yet.
        await _ola.Billing.AssertCallRefusedAsync(
            "U1936",
            null,
            "billing_app.invoice_issue",
            new { id = correction, row_version = version },
            "number"
        );
    }

    [Fact]
    public async Task OnlyAnIssuedInvoiceAndOnlyOneAtATime()
    {
        var draft = await _ola.AddDraftAsync(_client, 100m);
        await RefusedAsync("U1938", draft);
        await _ola.IssueAsync(draft);
        var correction = await _ola.CorrectAsync(draft);
        await RefusedAsync("U1939", draft);
        await _ola.ChangePriceAsync(correction, 1m);
        Assert.StartsWith("KOR/", await _ola.IssueAsync(correction), StringComparison.Ordinal);
        await RefusedAsync("U1938", correction);

        Task RefusedAsync(string code, Guid invoice) =>
            _ola.Billing.AssertCallRefusedAsync(
                code,
                null,
                "billing_app.invoice_correct",
                new { invoice_id = invoice, reason = "Wrong" },
                "id"
            );
    }

    private async Task CorrectToAsync(Guid invoice, decimal price)
    {
        var correction = await _ola.CorrectAsync(invoice);
        await _ola.ChangePriceAsync(correction, price);
        await _ola.IssueAsync(correction);
    }
}
