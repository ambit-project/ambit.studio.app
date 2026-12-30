using System.Globalization;
using Npgsql;

namespace Studio.Billing.Tests.Support;

/// <summary>Somebody who makes invoices, with a client of their own, because tests share the database.</summary>
public sealed class Accountant : IAsyncDisposable
{
    private readonly TestDatabase _database;

    private Accountant(TestDatabase database, NpgsqlConnection billing, NpgsqlConnection admin)
    {
        _database = database;
        Billing = billing;
        Admin = admin;
    }

    /// <summary>As the service, with its rights.</summary>
    public NpgsqlConnection Billing { get; }

    /// <summary>For what no service may do. Acts as the same person.</summary>
    public NpgsqlConnection Admin { get; }

    public static async Task<Accountant> StartAsync(TestDatabase database, string role = "accountant")
    {
        var person = await database.AddPersonAsync([role]);
        var billing = await database.OpenAsync("studio_billing");
        await billing.ActAsAsync(person.Id);
        var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync(person.Id);
        await admin.ExecuteAsync(
            """
            insert into billing.sellers (name, tax_id, address, bank_account)
            values ('Studio', '5260250274', 'Long Street 1', '61109010140000071219812874') on conflict do nothing
            """
        );
        return new Accountant(database, billing, admin);
    }

    public async ValueTask DisposeAsync()
    {
        await Billing.DisposeAsync();
        await Admin.DisposeAsync();
    }

    /// <summary>The same person at another computer.</summary>
    public async Task<NpgsqlConnection> OpenAnotherAsync()
    {
        var other = await _database.OpenAsync("studio_billing");
        await other.ActAsAsync(Guid.Parse(await Admin.OneAsync("select current_setting('app.actor_id')")));
        return other;
    }

    public async Task<Guid> AddClientAsync(string country = "PL")
    {
        var id = Guid.CreateVersion7();
        await ChangeClientAsync(id, 1, "Oak", country);
        return id;
    }

    public Task ChangeClientAsync(Guid id, int version, string name, string country = "PL") =>
        Billing.ExecuteAsync(
            $"call billing_internal.client_apply('{id}', {version}, '{name}', true, '123', 'Street', '{country}', 'a@b.example')"
        );

    public async Task<Guid> AddChargeAsync(
        Guid client,
        decimal price,
        string currency = "PLN",
        string chargedAt = "now()",
        string period = "null"
    )
    {
        var id = Guid.CreateVersion7();
        await Admin.ExecuteAsync(
            string.Create(
                CultureInfo.InvariantCulture,
                $"""
                insert into billing.charges (id, client_id, service_id, project_code, name, net_price, currency_code, period, charged_at)
                values ('{id}', '{client}', '{id}', 'P-1', 'Hosting', {price}, '{currency}', {period}, {chargedAt})
                """
            )
        );
        return id;
    }

    public async Task<int> PrepareAsync(Guid client, NpgsqlConnection? connection = null) =>
        (int)
            (
                await (connection ?? Billing).CallAsync(
                    "billing_app.drafts_prepare",
                    ("drafts_count", null),
                    ("client_id", client)
                )
            )["p_drafts_count"]!;

    /// <summary>A draft with one charge.</summary>
    public async Task<Guid> AddDraftAsync(Guid client, decimal price, string currency = "PLN")
    {
        await AddChargeAsync(client, price, currency);
        Assert.Equal(1, await PrepareAsync(client));
        return Guid.Parse(
            await Billing.OneAsync(
                $"select id::text from billing_app.invoices where client_id = '{client}' and number is null and kind = 'invoice'"
            )
        );
    }

    public async Task<Guid> AddInvoiceAsync(Guid client, decimal price, string currency = "PLN")
    {
        var draft = await AddDraftAsync(client, price, currency);
        await IssueAsync(draft);
        return draft;
    }

    public async Task<string> IssueAsync(Guid invoice, NpgsqlConnection? connection = null, DateOnly? on = null) =>
        (string)
            (
                await (connection ?? Billing).CallAsync(
                    "billing_app.invoice_issue",
                    ("id", invoice),
                    ("row_version", await VersionAsync(invoice, connection)),
                    ("number", null),
                    ("issued_on", on)
                )
            )["p_number"]!;

    public async Task<Guid> CorrectAsync(Guid invoice) =>
        (Guid)
            (
                await Billing.CallAsync(
                    "billing_app.invoice_correct",
                    ("invoice_id", invoice),
                    ("reason", "Wrong price"),
                    ("id", null)
                )
            )["p_id"]!;

    /// <summary>The only line gets another price.</summary>
    public async Task ChangePriceAsync(Guid invoice, decimal price, decimal quantity = 1) =>
        await Billing.CallAsync("billing_app.draft_line_change", [.. await LineAsync(invoice, price, quantity)]);

    public async Task<(string Name, object? Value)[]> LineAsync(Guid invoice, decimal price, decimal quantity = 1)
    {
        var line = (
            await Billing.OneAsync(
                $"select concat_ws('|', id, vat_code, description) from billing_app.invoice_lines where invoice_id = '{invoice}'"
            )
        ).Split('|');
        return
        [
            ("id", Guid.Parse(line[0])),
            ("description", line[2]),
            ("quantity", quantity),
            ("unit_price", price),
            ("vat_code", line[1]),
            ("row_version", await VersionAsync(invoice)),
        ];
    }

    public async Task<Guid> PayAsync(Guid client, decimal amount, string currency = "PLN", int daysAgo = 0) =>
        (Guid)
            (
                await Billing.CallAsync(
                    "billing_app.payment_add",
                    ("client_id", client),
                    ("received_on", (await TodayAsync()).AddDays(-daysAgo)),
                    ("amount", amount),
                    ("currency_code", currency),
                    ("id", null)
                )
            )["p_id"]!;

    /// <summary>In Poland, as the database counts it.</summary>
    public async Task<DateOnly> TodayAsync() =>
        DateOnly.Parse(await Admin.OneAsync("select billing.today()::text"), CultureInfo.InvariantCulture);

    public async Task<long> VersionAsync(Guid invoice, NpgsqlConnection? connection = null) =>
        long.Parse(
            await (connection ?? Billing).OneAsync(
                $"select row_version::text from billing_app.invoices where id = '{invoice}'"
            ),
            CultureInfo.InvariantCulture
        );

    /// <summary>The state and the money of each invoice, in the order of issuing.</summary>
    public Task<List<string>> InvoicesAsync(Guid client) =>
        Billing.RowsAsync(
            $"""
            select concat_ws(' ', kind, status, currency_code, net, vat, gross, paid)
            from billing_app.invoices where client_id = '{client}' order by id
            """
        );
}
