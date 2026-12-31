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
        var billing = await database.OpenAsync("app");
        await billing.ActAsAsync(person.Id);
        var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync(person.Id);
        await admin.ExecuteAsync(
            """
            insert into billing.sellers (name, tax_id, address, bank_account)
            values ('Studio', '0009001001', 'Long Street 1', '61109010140000071219812874') on conflict do nothing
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
        var other = await _database.OpenAsync("app");
        await other.ActAsAsync(await Admin.OneAsync<Guid>("select current_setting('app.actor_id')::uuid"));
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
            "call billing_internal.client_apply(@id, @version, @name, true, '123', 'Street', @country, 'a@b.example')",
            new
            {
                id,
                version,
                name,
                country,
            }
        );

    /// <summary>The time and the period are SQL, so they can be counted from now.</summary>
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
            $"""
            insert into billing.charges (id, client_id, service_id, project_code, name, net_price, currency_code, period, charged_at)
            values (@id, @client, @id, 'P-1', 'Hosting', @price, @currency, {period}, {chargedAt})
            """,
            new
            {
                id,
                client,
                price,
                currency,
            }
        );
        return id;
    }

    public async Task<int> PrepareAsync(Guid client, NpgsqlConnection? connection = null)
    {
        var answer = await (connection ?? Billing).CallAsync(
            "billing_app.drafts_prepare",
            new { client_id = client },
            "drafts_count"
        );
        return answer.Get<int>("drafts_count");
    }

    /// <summary>A draft with one charge.</summary>
    public async Task<Guid> AddDraftAsync(Guid client, decimal price, string currency = "PLN")
    {
        await AddChargeAsync(client, price, currency);
        Assert.Equal(1, await PrepareAsync(client));
        return await Billing.OneAsync<Guid>(
            "select id from billing_app.invoices where client_id = @client and number is null and kind = 'invoice'",
            new { client }
        );
    }

    public async Task<Guid> AddInvoiceAsync(Guid client, decimal price, string currency = "PLN")
    {
        var draft = await AddDraftAsync(client, price, currency);
        await IssueAsync(draft);
        return draft;
    }

    public async Task<string> IssueAsync(Guid invoice, NpgsqlConnection? connection = null, DateOnly? on = null)
    {
        var answer = await (connection ?? Billing).CallAsync(
            "billing_app.invoice_issue",
            new
            {
                id = invoice,
                row_version = await VersionAsync(invoice, connection),
                issued_on = on,
            },
            "number"
        );
        return answer.Get<string>("number");
    }

    public Task<Guid> CorrectAsync(Guid invoice) =>
        Billing.CreateAsync("billing_app.invoice_correct", new { invoice_id = invoice, reason = "Wrong price" });

    /// <summary>The only line gets another price.</summary>
    public async Task ChangePriceAsync(Guid invoice, decimal price, decimal quantity = 1) =>
        await Billing.CallAsync("billing_app.draft_line_change", await LineAsync(invoice, price, quantity));

    /// <summary>The only line with another price, to be changed or refused.</summary>
    public async Task<Dictionary<string, object?>> LineAsync(Guid invoice, decimal price, decimal quantity = 1)
    {
        var line = (
            await Billing.OneAsync<string>(
                "select vat_code || '|' || description from billing_app.invoice_lines where invoice_id = @invoice",
                new { invoice }
            )
        ).Split('|');
        return new()
        {
            ["id"] = await LineIdAsync(invoice),
            ["description"] = line[1],
            ["quantity"] = quantity,
            ["unit_price"] = price,
            ["vat_code"] = line[0],
            ["row_version"] = await VersionAsync(invoice),
        };
    }

    public Task<Guid> LineIdAsync(Guid invoice) =>
        Billing.OneAsync<Guid>("select id from billing_app.invoice_lines where invoice_id = @invoice", new { invoice });

    public async Task<Guid> PayAsync(Guid client, decimal amount, string currency = "PLN", int daysAgo = 0) =>
        await Billing.CreateAsync(
            "billing_app.payment_add",
            new
            {
                client_id = client,
                received_on = (await TodayAsync()).AddDays(-daysAgo),
                amount,
                currency_code = currency,
            }
        );

    /// <summary>In Poland, as the database counts it.</summary>
    public Task<DateOnly> TodayAsync() => Admin.OneAsync<DateOnly>("select billing.today()");

    public Task<long> VersionAsync(Guid invoice, NpgsqlConnection? connection = null) =>
        (connection ?? Billing).OneAsync<long>(
            "select row_version from billing_app.invoices where id = @invoice",
            new { invoice }
        );

    /// <summary>The state and the money of each invoice, in the order of issuing.</summary>
    public Task<List<string>> InvoicesAsync(Guid client) =>
        Billing.RowsAsync<string>(
            """
            select concat_ws(' ', kind, status, currency_code, net, vat, gross, paid)
            from billing_app.invoices where client_id = @client order by id
            """,
            new { client }
        );
}
