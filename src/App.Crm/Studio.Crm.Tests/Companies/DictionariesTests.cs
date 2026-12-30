namespace Studio.Crm.Tests.Companies;

public sealed class DictionariesTests(TestDatabase database) : IAsyncLifetime
{
    private SalesPerson _anna = null!;

    public async ValueTask InitializeAsync() => _anna = await SalesPerson.StartAsync(database);

    public ValueTask DisposeAsync() => _anna.DisposeAsync();

    private async Task<Guid> CreateAsync(params (string Name, object? Value)[] more) =>
        (Guid)(await _anna.Crm.CallAsync("crm_app.company_create", [("name", "X"), ("id", null), .. more]))["p_id"]!;

    [Fact]
    public async Task SizesDoNotOverlap() =>
        Assert.Equal(
            ["employees_0_10 0–10", "employees_11_50 11–50", "employees_51_100 51–100", "employees_over_100 over 100"],
            await _anna.Crm.RowsAsync("select code || ' ' || name from crm_app.company_sizes order by position")
        );

    [Fact]
    public async Task ACompanyShowsTheNamesAndIsPolishUnlessSaidOtherwise()
    {
        var german = await CreateAsync(
            ("country_code", "DE"),
            ("industry_code", "it"),
            ("size_code", "employees_11_50")
        );
        var other = await CreateAsync();
        const string sql = """
            select concat_ws(', ', country_name, coalesce(industry_name, '-'), coalesce(size_name, '-'))
            from crm_app.companies where id =
            """;

        Assert.Equal("Germany, IT, 11–50", await _anna.Crm.OneAsync($"{sql} '{german}'"));
        Assert.Equal("Poland, -, -", await _anna.Crm.OneAsync($"{sql} '{other}'"));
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
            ("name", "X"),
            ("id", null),
            (field, value)
        );

    [Fact]
    public async Task ATaxNumberDependsOnTheCountry()
    {
        var number = SalesPerson.NewTaxId();
        await CreateAsync(("tax_id", number));
        // The same digits in another country are another company.
        var german = await CreateAsync(("country_code", "DE"), ("tax_id", $"{number[..3]} {number[3..]}"));
        Assert.Equal(number, await _anna.Crm.OneAsync($"select tax_id from crm_app.companies where id = '{german}'"));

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
                ("name", "X"),
                ("id", null),
                ("country_code", country),
                ("tax_id", wrong)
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
        var made = await admin.CallAsync(
            "crm_app.company_create",
            ("name", "Farm"),
            ("id", null),
            ("industry_code", "agriculture")
        );
        await admin.ExecuteAsync("update crm.industries set is_active = false where code = 'agriculture'");
        var version = long.Parse(
            await admin.OneAsync($"select row_version::text from crm_app.companies where id = '{made["p_id"]}'"),
            System.Globalization.CultureInfo.InvariantCulture
        );

        await admin.CallAsync(
            "crm_app.company_update",
            ("id", made["p_id"]),
            ("name", "Farm"),
            ("country_code", "PL"),
            ("row_version", version),
            ("phone", "123"),
            ("industry_code", "agriculture")
        );
        await admin.AssertCallRefusedAsync(
            "U1064",
            "industry_code",
            "crm_app.company_create",
            ("name", "New farm"),
            ("id", null),
            ("industry_code", "agriculture")
        );
    }
}
