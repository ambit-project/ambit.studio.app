namespace Studio.Crm.Tests.Companies;

public sealed class CompanySearchTests(TestDatabase database) : IAsyncLifetime
{
    private SalesPerson _anna = null!;

    public async ValueTask InitializeAsync() => _anna = await SalesPerson.StartAsync(database);

    public ValueTask DisposeAsync() => _anna.DisposeAsync();

    [Fact]
    public async Task InASearchTheSpecialCharactersMeanThemselves()
    {
        var mark = Guid.NewGuid().ToString("N");
        await _anna.AddCompanyAsync($"100% {mark}");
        await _anna.AddCompanyAsync($"100x {mark}");

        Assert.Equal(
            [$"100% {mark}"],
            await _anna.Crm.RowsAsync<string>(
                "select name from crm_app.companies_search(@phrase)",
                new { phrase = $"0% {mark}" }
            )
        );
        Assert.Equal(
            1,
            await _anna.Crm.OneAsync<long>(
                "select total from crm_app.companies_count(@phrase)",
                new { phrase = $"0% {mark}" }
            )
        );
        Assert.Equal(
            2,
            await _anna.Crm.OneAsync<long>("select total from crm_app.companies_count(@mark)", new { mark })
        );
    }

    [Theory]
    [InlineData("p_country_code => 'PL'", 1)]
    [InlineData("p_country_code => 'DE'", 0)]
    [InlineData("p_industry_code => 'none'", 0)]
    [InlineData("p_size_code => 'none'", 0)]
    public async Task TheCountHasTheFiltersOfTheList(string filter, int expected)
    {
        var mark = Guid.NewGuid().ToString("N");
        await _anna.AddCompanyAsync(mark);

        Assert.Equal(
            expected,
            await _anna.Crm.OneAsync<long>($"select total from crm_app.companies_count(@mark, {filter})", new { mark })
        );
    }

    /// <summary>As the service asks, through the view. The rows are never committed.</summary>
    [Theory]
    [InlineData("select id from crm_app.companies where name ilike '%zażółć%' or tax_id ilike '%zażółć%'")]
    [InlineData("select id from crm_app.leads where company_name ilike '%zażółć%'")]
    public async Task ASearchUsesTheIndex(string sql)
    {
        await using var admin = await database.OpenAsync("postgres");
        await using var transaction = await admin.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await admin.ExecuteAsync(
            """
            -- Without triggers, and without a lock that others would wait for.
            set local session_replication_role = replica;
            insert into crm.companies (name, created_by) select 'Company ' || md5(i::text), uuidv7() from generate_series(1, 20000) i;
            insert into crm.companies (name, created_by) values ('Zażółć', uuidv7());
            insert into crm.leads (company_id, title, owner_id, estimated_value, currency_code)
            select id, 'Lead', uuidv7(), 1, 'PLN' from crm.companies;
            -- As autovacuum does. New rows wait in a list that every search would have to read.
            select gin_clean_pending_list('crm.ix_companies_search');
            analyze crm.companies, crm.leads;
            set local role app;
            """
        );

        Assert.Contains("ix_companies_search", string.Join('\n', await admin.RowsAsync<string>($"explain {sql}")));
    }
}
