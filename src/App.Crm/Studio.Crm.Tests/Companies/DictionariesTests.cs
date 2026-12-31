namespace Studio.Crm.Tests.Companies;

public sealed class DictionariesTests(TestDatabase database) : IAsyncLifetime
{
    private SalesPerson _anna = null!;

    public async ValueTask InitializeAsync() => _anna = await SalesPerson.StartAsync(database);

    public ValueTask DisposeAsync() => _anna.DisposeAsync();

    private Task<Guid> CreateAsync(Dictionary<string, object?>? more = null) =>
        _anna.Crm.CreateAsync("crm_app.company_create", new Dictionary<string, object?>(more ?? []) { ["name"] = "X" });

    [Fact]
    public async Task SizesDoNotOverlap() =>
        Assert.Equal(
            ["employees_0_10 0–10", "employees_11_50 11–50", "employees_51_100 51–100", "employees_over_100 over 100"],
            await _anna.Crm.RowsAsync<string>("select code || ' ' || name from crm_app.company_sizes order by position")
        );

    [Fact]
    public async Task ACompanyShowsTheNamesAndIsPolishUnlessSaidOtherwise()
    {
        var german = await CreateAsync(
            new()
            {
                ["country_code"] = "DE",
                ["industry_code"] = "it",
                ["size_code"] = "employees_11_50",
            }
        );
        var other = await CreateAsync();
        const string sql = """
            select concat_ws(', ', country_name, coalesce(industry_name, '-'), coalesce(size_name, '-'))
            from crm_app.companies where id = @id
            """;

        Assert.Equal("Germany, IT, 11–50", await _anna.Crm.OneAsync<string>(sql, new { id = german }));
        Assert.Equal("Poland, -, -", await _anna.Crm.OneAsync<string>(sql, new { id = other }));
    }

    [Theory]
    [InlineData("country_code", "XX", "U1063")]
    [InlineData("country_code", "pl", "U1063")]
    [InlineData("country_code", null, "U1063")]
    [InlineData("industry_code", "magic", "U1064")]
    [InlineData("size_code", "11-50", "U1065")]
    public async Task AnUnknownCodeIsRefused(string field, string? value, string code) =>
        await _anna.Crm.AssertCallRefusedAsync(
            code,
            field,
            "crm_app.company_create",
            new Dictionary<string, object?> { ["name"] = "X", [field] = value },
            "id"
        );

    [Fact]
    public async Task ATaxNumberDependsOnTheCountry()
    {
        var number = SalesPerson.NewTaxId();
        await CreateAsync(new() { ["tax_id"] = number });
        // The same digits in another country are another company.
        var german = await CreateAsync(new() { ["country_code"] = "DE", ["tax_id"] = $"{number[..3]} {number[3..]}" });
        Assert.Equal(
            number,
            await _anna.Crm.OneAsync<string>("select tax_id from crm_app.companies where id = @german", new { german })
        );

        foreach (
            var (country, wrong, code) in ((string, string, string)[])
                [
                    ("DE", number, "U1902"),
                    ("DE", "A", "U1061"),
                    ("DE", "12/34", "U1061"),
                    ("PL", "DE123456789", "U1061"),
                ]
        )
        {
            await _anna.Crm.AssertCallRefusedAsync(
                code,
                "tax_id",
                "crm_app.company_create",
                new
                {
                    name = "X",
                    country_code = country,
                    tax_id = wrong,
                },
                "id"
            );
        }
    }

    /// <summary>In a transaction that never commits, because the dictionary is for all tests.</summary>
    [Fact]
    public async Task ACodeThatIsNotActiveStaysButCannotBeChosen()
    {
        await using var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync(_anna.Id);
        await using var transaction = await admin.BeginTransactionAsync(TestContext.Current.CancellationToken);
        var farm = await admin.CreateAsync(
            "crm_app.company_create",
            new { name = "Farm", industry_code = "agriculture" }
        );
        await admin.ExecuteAsync("update crm.industries set is_active = false where code = 'agriculture'");
        var version = await admin.OneAsync<long>(
            "select row_version from crm_app.companies where id = @farm",
            new { farm }
        );

        await admin.ChangeAsync(
            "crm_app.company_update",
            new
            {
                id = farm,
                name = "Farm",
                country_code = "PL",
                row_version = version,
                phone = "123",
                industry_code = "agriculture",
            }
        );
        await admin.AssertCallRefusedAsync(
            "U1064",
            "industry_code",
            "crm_app.company_create",
            new { name = "New farm", industry_code = "agriculture" },
            "id"
        );
    }
}
