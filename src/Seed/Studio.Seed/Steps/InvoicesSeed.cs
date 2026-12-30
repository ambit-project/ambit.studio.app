using Studio.Seed.Database;
using Studio.Seed.Samples;

namespace Studio.Seed.Steps;

/// <summary>
/// Invoices of the last months, their payments and one correction. All of it is one transaction, because the numbers go
/// with the dates: an invoice that is missing could not be added later.
/// </summary>
internal sealed class InvoicesSeed(DateTime now) : ISeedStep
{
    private sealed record Invoice(
        Guid Id,
        string Number,
        Guid ClientId,
        string Currency,
        decimal Gross,
        DateTime DueOn
    );

    private sealed record Line(Guid Id, string Description, decimal Price, string Vat);

    public string Name => "Invoices";

    public async Task<(int Added, int Existing)> RunAsync(SeedDatabase database)
    {
        var (added, existing) = (0, 0);
        await database.WriteAsync(SeedDatabase.Auth, Guid.Empty, async work =>
        {
            var actor = await work.OneAsync<Guid>(
                "select id from auth.users where login = @Login",
                AccountsSeed.Accountant
            );
            await work.ActAsync(SeedDatabase.Billing, actor);
            existing = await work.OneAsync<int>("select count(*)::integer from billing_app.invoices");
            if (existing == 0)
            {
                await AddSellerAsync(work);
                added = await AddInvoicesAsync(work, await AddTermsAsync(work));
            }
        });
        return (added, existing);
    }

    private static async Task AddSellerAsync(SeedDatabase database)
    {
        if (await database.OneAsync<bool>("select not exists (select from billing_app.sellers)"))
        {
            await database.ExecuteAsync(
                """
                call billing_app.seller_change(
                    p_name => 'Studio Example', p_tax_id => '5260250274', p_address => 'Long Street 1, 00-001 Warsaw',
                    p_bank_account => 'PL61 1090 1014 0000 0712 1981 2874', p_row_version => null)
                """,
                new { }
            );
        }
    }

    /// <summary>The sample clients, and nobody that a person has added.</summary>
    private static async Task<Guid[]> AddTermsAsync(SeedDatabase database)
    {
        var clients = new List<Guid>();
        foreach (var company in SampleCompanies.All)
        {
            var found = await database.AllAsync<Guid>(
                "select id from billing_app.clients where tax_id = @TaxId and country_code = @Country",
                company
            );
            clients.AddRange(found);
        }
        for (var i = 0; i < clients.Count; i++)
        {
            if (SampleBilling.PaymentDays(i) is not 14 and var days)
            {
                await database.ExecuteAsync(
                    "call billing_app.client_payment_days_set(@client, @days)",
                    new { client = clients[i], days }
                );
            }
        }
        return [.. clients];
    }

    private async Task<int> AddInvoicesAsync(SeedDatabase database, Guid[] clients)
    {
        var count = 0;
        var thisMonth = new DateTime(now.Year, now.Month, 1, 12, 0, 0, DateTimeKind.Utc);
        for (var month = 1 - SampleBilling.Months; month <= 0; month++)
        {
            var issued = thisMonth.AddMonths(month).AddDays(-1);
            foreach (var draft in await PrepareAsync(database, clients, issued))
            {
                await IssueAsync(database, draft, issued);
                var invoice = await database.OneAsync<Invoice>(
                    """
                    select id, number, client_id as ClientId, currency_code as Currency, gross, due_on::timestamp as DueOn
                    from billing_app.invoices where id = @draft
                    """,
                    new { draft }
                );
                await PayAsync(database, invoice, count);
                if (count == SampleBilling.Corrected)
                {
                    await CorrectAsync(database, invoice.Id, issued);
                }
                count++;
            }
        }
        return count;
    }

    private static async Task<List<Guid>> PrepareAsync(SeedDatabase database, Guid[] clients, DateTime issued)
    {
        foreach (var client in clients)
        {
            await database.ExecuteAsync(
                "call billing_app.drafts_prepare(p_drafts_count => null, p_until => @until, p_client_id => @client)",
                new { until = DateOnly.FromDateTime(issued), client }
            );
        }
        return await database.AllAsync<Guid>("select id from billing_app.invoices where number is null order by id");
    }

    /// <summary>Moved to the past before it is issued, because later nobody can change it.</summary>
    private static async Task IssueAsync(SeedDatabase database, Guid draft, DateTime issued)
    {
        // The draft, and then its sums.
        await database.MoveToPastAsync(SeedDatabase.Billing, "billing.invoices", draft, [issued, issued]);
        await database.ExecuteAsync(
            """
            call billing_app.invoice_issue(
                p_id => @draft, p_row_version => @version, p_number => null, p_issued_on => @on)
            """,
            new
            {
                draft,
                version = await VersionAsync(database, draft),
                on = DateOnly.FromDateTime(issued),
            }
        );
        await database.BecomeAsync(SeedDatabase.Audit);
        await database.ExecuteAsync(
            "update audit.change_log set changed_at = @issued where row_id = @draft and changed_at > @issued",
            new { draft, issued }
        );
        await database.BecomeAsync(SeedDatabase.Billing);
    }

    private static async Task CorrectAsync(SeedDatabase database, Guid invoice, DateTime issued)
    {
        var correction = await database.CallAsync<Guid>(
            "call billing_app.invoice_correct(p_invoice_id => @invoice, p_reason => 'A discount was missing', p_id => null)",
            new { invoice }
        );
        var line = await database.OneAsync<Line>(
            """
            select id, description, round(unit_price * 0.9, 2) as Price, vat_code as Vat
            from billing_app.invoice_lines where invoice_id = @correction and position = 1
            """,
            new { correction }
        );
        await database.ExecuteAsync(
            """
            call billing_app.draft_line_change(
                p_id => @Id, p_description => @Description, p_quantity => 1, p_unit_price => @Price, p_vat_code => @Vat,
                p_row_version => @version)
            """,
            new
            {
                line.Id,
                line.Description,
                line.Price,
                line.Vat,
                version = await VersionAsync(database, correction),
            }
        );
        await IssueAsync(database, correction, issued);
    }

    private static Task<long> VersionAsync(SeedDatabase database, Guid invoice) =>
        database.OneAsync<long>("select row_version from billing_app.invoices where id = @invoice", new { invoice });

    private async Task PayAsync(SeedDatabase database, Invoice invoice, int number)
    {
        if (
            SampleBilling.DaysToPay(number) is not { } days
            || DateTime.SpecifyKind(invoice.DueOn, DateTimeKind.Utc).AddDays(days).AddHours(9) is var received
                && received > now
        )
        {
            return;
        }
        var payment = await database.CallAsync<Guid>(
            """
            call billing_app.payment_add(
                p_client_id => @ClientId, p_received_on => @on, p_amount => @amount, p_currency_code => @Currency, p_id => null,
                p_title => @Number)
            """,
            new
            {
                invoice.Number,
                invoice.ClientId,
                invoice.Currency,
                on = DateOnly.FromDateTime(received),
                amount = decimal.Round(invoice.Gross * SampleBilling.Share(number), 2),
            }
        );
        await database.MoveToPastAsync(SeedDatabase.Billing, "billing.payments", payment, [received]);
    }
}
