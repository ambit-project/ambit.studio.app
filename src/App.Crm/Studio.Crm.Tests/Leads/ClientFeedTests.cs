namespace Studio.Crm.Tests.Leads;

/// <summary>What delivery gets to know. No service of delivery runs here, so nobody else takes the changes.</summary>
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
    public async Task ACompanyThatIsNotAClientStaysInTheCrm()
    {
        var company = await _anna.AddCompanyAsync("Birch");
        await RenameAsync(company, "Birch and Sons");

        await using var admin = await database.OpenAsync("postgres");
        Assert.Empty(await admin.RowsAsync($"select name from crm.client_changes where client_id = '{company}'"));
    }

    private async Task RenameAsync(Guid company, string name) =>
        await _anna.Crm.CallAsync(
            "crm_app.company_update",
            ("id", company),
            ("name", name),
            ("country_code", "PL"),
            ("row_version", await _anna.VersionAsync("companies", company))
        );
}
