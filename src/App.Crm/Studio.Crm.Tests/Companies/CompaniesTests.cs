namespace Studio.Crm.Tests.Companies;

public sealed class CompaniesTests(TestDatabase database) : IAsyncLifetime
{
    private SalesPerson _anna = null!;

    public async ValueTask InitializeAsync() => _anna = await SalesPerson.StartAsync(database);

    public ValueTask DisposeAsync() => _anna.DisposeAsync();

    [Fact]
    public async Task ATaxNumberIsSavedAsDigitsAndBelongsToOneCompany()
    {
        var taxId = SalesPerson.NewTaxId();
        var typed = $" PL {taxId[..3]}-{taxId[3..6]}-{taxId[6..8]}-{taxId[8..]}";
        var made = await _anna.Crm.CallAsync(
            "crm_app.company_create",
            ("name", "  Zażółć  "),
            ("id", null),
            ("tax_id", typed)
        );

        Assert.Equal(
            $"Zażółć {taxId}",
            await _anna.Crm.OneAsync($"select name || ' ' || tax_id from crm_app.companies where id = '{made["p_id"]}'")
        );
        await _anna.Crm.AssertCallRefusedAsync(
            "U1902",
            "tax_id",
            "crm_app.company_create",
            ("name", "Other"),
            ("id", null),
            ("tax_id", taxId)
        );
    }

    [Theory]
    [InlineData("tax_id", "5260250275", "U1061")]
    [InlineData("tax_id", "526025027", "U1061")]
    [InlineData("tax_id", "abc", "U1061")]
    [InlineData("tax_id", "526025O274", "U1061")]
    [InlineData("email", "nobody", "U1062")]
    [InlineData("email", "a@b c", "U1062")]
    [InlineData("phone", "123456789012345678901234567890123456789012345678901", "U1002")]
    public async Task AWrongFieldIsRefusedAtThatField(string field, string value, string code) =>
        await _anna.Crm.AssertCallRefusedAsync(
            code,
            field,
            "crm_app.company_create",
            ("name", "X"),
            ("id", null),
            (field, value)
        );

    [Fact]
    public async Task ACompanyNeedsAName()
    {
        foreach (var name in (string?[])[null, "", "  "])
        {
            await _anna.Crm.AssertCallRefusedAsync(
                "U1001",
                "name",
                "crm_app.company_create",
                ("name", name),
                ("id", null)
            );
        }
    }

    [Fact]
    public async Task AnOldVersionChangesNothing()
    {
        var company = await _anna.AddCompanyAsync("First");
        var version = await _anna.VersionAsync("companies", company);
        var changed = await _anna.Crm.CallAsync(
            "crm_app.company_update",
            ("id", company),
            ("name", "Second"),
            ("country_code", "PL"),
            ("row_version", version)
        );

        Assert.Equal(await _anna.VersionAsync("companies", company), changed["p_row_version"]);
        await _anna.Crm.AssertCallRefusedAsync(
            "U1901",
            null,
            "crm_app.company_update",
            ("id", company),
            ("name", "Third"),
            ("country_code", "PL"),
            ("row_version", version)
        );
        await _anna.Crm.AssertCallRefusedAsync(
            "U1403",
            null,
            "crm_app.company_update",
            ("id", Guid.NewGuid()),
            ("name", "Third"),
            ("country_code", "PL"),
            ("row_version", version)
        );
        Assert.Equal("Second", await _anna.Crm.OneAsync($"select name from crm_app.companies where id = '{company}'"));
    }

    [Fact]
    public async Task SavingWithoutAChangeLeavesNoTrace()
    {
        var company = await _anna.AddCompanyAsync("Same");
        var version = await _anna.VersionAsync("companies", company);

        await _anna.Crm.CallAsync(
            "crm_app.company_update",
            ("id", company),
            ("name", " Same "),
            ("country_code", "PL"),
            ("row_version", version)
        );

        Assert.Equal(version, await _anna.VersionAsync("companies", company));
        Assert.Equal(
            """Test Person {} -> {"name": "Same", "email": null, "phone": null, "tax_id": null, "address": null, "size_code": null, "client_since": null, "country_code": "PL", "industry_code": null, "responsible_id": null}""",
            await _anna.Crm.OneAsync(
                $"""
                select format('%s %s -> %s', actor_name, before, after) from crm_app.company_changes
                where company_id = '{company}'
                """
            )
        );
    }

    [Fact]
    public async Task OnlyWhatAnInvoiceShowsGoesToTheOtherServices()
    {
        var company = await _anna.AddCompanyAsync("Before");
        await RenameAsync("Still not a client", null);
        await _anna.WinAsync(await _anna.AddLeadAsync(company));
        await RenameAsync("Still not a client", "123");
        await RenameAsync("Client", "123");

        await using var admin = await database.OpenAsync("postgres");
        Assert.Equal(
            ["1 Still not a client billing,delivery", "2 Client billing,delivery"],
            await admin.RowsAsync(
                $"""
                select version || ' ' || name || ' ' || string_agg(consumer, ',' order by consumer)
                from crm.client_changes where client_id = '{company}' group by version, name order by version
                """
            )
        );

        async Task RenameAsync(string name, string? phone) =>
            await _anna.Crm.CallAsync(
                "crm_app.company_update",
                ("id", company),
                ("name", name),
                ("country_code", "PL"),
                ("row_version", await _anna.VersionAsync("companies", company)),
                ("phone", phone)
            );
    }
}
