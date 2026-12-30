namespace Studio.Crm.Tests.Leads;

/// <summary>What the other services get to know. None of them runs here, so nobody else takes the changes.</summary>
public sealed class ClientFeedTests(TestDatabase database) : IAsyncLifetime
{
    private const string Take =
        "select client_id || ' ' || version || ' ' || name from crm_feed.client_changes_take(1000)";

    private SalesPerson _anna = null!;

    public async ValueTask InitializeAsync() => _anna = await SalesPerson.StartAsync(database);

    public ValueTask DisposeAsync() => _anna.DisposeAsync();

    [Fact]
    public async Task AChangeIsTakenOnceAndOnlyWhenItIsSaved()
    {
        var token = TestContext.Current.CancellationToken;
        var company = await _anna.AddCompanyAsync("Oak");
        await _anna.WinAsync(await _anna.AddLeadAsync(company));
        await RenameAsync(company, "Oak and Sons");
        string[] mine = [$"{company} 1 Oak", $"{company} 2 Oak and Sons"];
        await using var first = await database.OpenAsync("studio_delivery");
        await using var second = await database.OpenAsync("studio_delivery");

        await using (var interrupted = await first.BeginTransactionAsync(token))
        {
            Assert.Equal(mine, await MineAsync(first));
            // Another copy of the service does not wait, and does not get the same.
            Assert.Empty(await MineAsync(second));
            await interrupted.RollbackAsync(token);
        }

        Assert.Equal(mine, await MineAsync(second));
        Assert.Empty(await MineAsync(first));

        async Task<string[]> MineAsync(Npgsql.NpgsqlConnection connection) =>
            [
                .. (await connection.RowsAsync(Take))
                    .Where(row => row.StartsWith($"{company}", StringComparison.Ordinal))
                    .Order(StringComparer.Ordinal),
            ];
    }

    [Fact]
    public async Task BillingHasItsOwnRowsWithWhatAnInvoiceShows()
    {
        var company = await _anna.AddCompanyAsync("Elm");
        await _anna.WinAsync(await _anna.AddLeadAsync(company));
        await UpdateAsync(company, ("name", "Elm"), ("email", "office@elm.example"), ("address", "Elm Street 2"));
        // The CRM keeps this one for itself.
        await UpdateAsync(
            company,
            ("name", "Elm"),
            ("email", "office@elm.example"),
            ("address", "Elm Street 2"),
            ("phone", "123")
        );
        await using var billing = await database.OpenAsync("studio_billing");
        await using var delivery = await database.OpenAsync("studio_delivery");

        Assert.Contains($"{company} 2 Elm", await delivery.RowsAsync(Take));
        Assert.Equal(
            ["1 Elm PL", "2 Elm PL Elm Street 2 office@elm.example"],
            await billing.RowsAsync(
                $"""
                select concat_ws(' ', version, name, country_code, address, email)
                from crm_feed.billing_client_changes_take(1000) where client_id = '{company}' order by version
                """
            )
        );
        await delivery.AssertRefusedAsync("42501", "select from crm_feed.billing_client_changes_take(1)");
        await billing.AssertRefusedAsync("42501", "select from crm_feed.client_changes_take(1)");
    }

    [Fact]
    public async Task ACompanyThatIsNotAClientStaysInTheCrm()
    {
        var company = await _anna.AddCompanyAsync("Birch");
        await RenameAsync(company, "Birch and Sons");

        await using var admin = await database.OpenAsync("postgres");
        Assert.Empty(await admin.RowsAsync($"select name from crm.client_changes where client_id = '{company}'"));
    }

    private Task RenameAsync(Guid company, string name) => UpdateAsync(company, ("name", name));

    private async Task UpdateAsync(Guid company, params (string Name, object? Value)[] fields) =>
        await _anna.Crm.CallAsync(
            "crm_app.company_update",
            [
                ("id", company),
                ("country_code", "PL"),
                ("row_version", await _anna.VersionAsync("companies", company)),
                .. fields,
            ]
        );
}
