namespace Studio.Crm.Tests.Companies;

/// <summary>Whose company it is, and who may change that.</summary>
public sealed class CompanyResponsibleTests(TestDatabase database) : IAsyncLifetime
{
    private SalesPerson _anna = null!;
    private SalesPerson _piotr = null!;
    private SalesPerson _ewa = null!;

    public async ValueTask InitializeAsync()
    {
        _anna = await SalesPerson.StartAsync(database);
        _piotr = await SalesPerson.StartAsync(database);
        _ewa = await SalesPerson.StartAsync(database, "sales_manager");
    }

    public async ValueTask DisposeAsync()
    {
        await _anna.DisposeAsync();
        await _piotr.DisposeAsync();
        await _ewa.DisposeAsync();
    }

    [Fact]
    public async Task ANewCompanyHasNobodyUnlessSomebodyIsChosen()
    {
        Assert.Equal("nobody false", await ResponsibleAsync(await _anna.AddCompanyAsync()));

        var made = await _anna.Crm.CallAsync("crm_app.company_create", New(_anna.Id));

        Assert.Equal($"{_anna.Id} true", await ResponsibleAsync((Guid)made["p_id"]!));
        await _anna.Crm.AssertCallRefusedAsync("U1301", "responsible_id", "crm_app.company_create", New(_piotr.Id));
        await _ewa.Crm.CallAsync("crm_app.company_create", New(_piotr.Id));
    }

    [Fact]
    public async Task ASalesPersonTakesAFreeCompanyAndGivesItUp()
    {
        var company = await _piotr.AddCompanyAsync();
        await _anna.Crm.AssertCallRefusedAsync(
            "U1301",
            "responsible_id",
            "crm_app.company_assign",
            await ToAsync(company, _piotr.Id)
        );

        var taken = await _anna.Crm.CallAsync("crm_app.company_assign", await ToAsync(company, _anna.Id));

        Assert.Equal(await _anna.VersionAsync("companies", company), taken["p_row_version"]);
        Assert.Equal($"{_anna.Id} true", await ResponsibleAsync(company));
        await _anna.Crm.AssertCallRefusedAsync(
            "U1301",
            "responsible_id",
            "crm_app.company_assign",
            await ToAsync(company, _piotr.Id)
        );
        await _anna.Crm.CallAsync("crm_app.company_assign", await ToAsync(company, null));
        Assert.Equal("nobody false", await ResponsibleAsync(company));
    }

    [Fact]
    public async Task ASalesPersonDoesNotTouchTheCompanyOfAnother()
    {
        var company = await _anna.AddCompanyAsync();
        await _anna.Crm.CallAsync("crm_app.company_assign", await ToAsync(company, _anna.Id));
        var version = await _anna.VersionAsync("companies", company);

        foreach (var person in (Guid?[])[_piotr.Id, null, _anna.Id])
        {
            await _piotr.Crm.AssertCallRefusedAsync(
                "U1301",
                null,
                "crm_app.company_assign",
                await ToAsync(company, person)
            );
        }

        Assert.Equal($"{_anna.Id} true", await ResponsibleAsync(company));
        Assert.Equal(version, await _anna.VersionAsync("companies", company));
    }

    [Fact]
    public async Task AManagerGivesAnyCompanyToAnybodyInSales()
    {
        var company = await _anna.AddCompanyAsync();
        foreach (var person in (Guid?[])[_anna.Id, _piotr.Id, null])
        {
            await _ewa.Crm.CallAsync("crm_app.company_assign", await ToAsync(company, person));
            Assert.Equal(person is null ? "nobody false" : $"{person} true", await ResponsibleAsync(company));
        }
    }

    [Fact]
    public async Task ACompanyIsOnlyForSomebodyWhoWorksInSales()
    {
        var delivery = await database.AddPersonAsync(["delivery"]);
        var blocked = await database.AddPersonAsync(["sales"]);
        var company = await _anna.AddCompanyAsync();
        await _ewa.Crm.CallAsync("crm_app.company_assign", await ToAsync(company, blocked.Id));
        var free = await _anna.AddCompanyAsync();
        await using var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync(_ewa.Id);
        await admin.RowsAsync($"update auth.users set is_active = false where id = '{blocked.Id}' returning id::text");

        foreach (var person in (Guid[])[delivery.Id, blocked.Id, Guid.NewGuid()])
        {
            await _ewa.Crm.AssertCallRefusedAsync(
                "U1023",
                "responsible_id",
                "crm_app.company_assign",
                await ToAsync(free, person)
            );
        }

        // Theirs stays with them until a manager gives it to somebody else.
        Assert.Equal($"{blocked.Id} true", await ResponsibleAsync(company));
        await _ewa.Crm.CallAsync("crm_app.company_assign", await ToAsync(company, _piotr.Id));
        Assert.Equal($"{_piotr.Id} true", await ResponsibleAsync(company));
    }

    [Fact]
    public async Task OfTwoPeopleWhoTakeACompanyTheSecondIsRefused()
    {
        var company = await _ewa.AddCompanyAsync();
        var seen = await ToAsync(company, _anna.Id);
        await using var transaction = await _anna.Crm.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await _anna.Crm.CallAsync("crm_app.company_assign", seen);

        // Waits for the lock of the first one.
        var second = _piotr.Crm.AssertCallRefusedAsync(
            "U1901",
            null,
            "crm_app.company_assign",
            ("id", company),
            ("responsible_id", _piotr.Id),
            seen[^1]
        );
        await transaction.CommitAsync(TestContext.Current.CancellationToken);
        await second;

        Assert.Equal($"{_anna.Id} true", await ResponsibleAsync(company));
    }

    [Fact]
    public async Task TheSamePersonAgainLeavesNoTrace()
    {
        var company = await _anna.AddCompanyAsync();
        await _anna.Crm.CallAsync("crm_app.company_assign", await ToAsync(company, _anna.Id));
        var version = await _anna.VersionAsync("companies", company);

        await _anna.Crm.CallAsync("crm_app.company_assign", await ToAsync(company, _anna.Id));

        Assert.Equal(version, await _anna.VersionAsync("companies", company));
        Assert.Equal(
            $$"""{"responsible_id": null} -> {"responsible_id": "{{_anna.Id}}"}""",
            await _anna.Crm.OneAsync(
                $$"""
                select string_agg(format('%s -> %s', before, after), ', ' order by id) from crm_app.company_changes
                where company_id = '{{company}}' and before <> '{}'
                """
            )
        );
    }

    [Fact]
    public async Task AChangeOfAnotherFieldKeepsThePerson()
    {
        var company = await _anna.AddCompanyAsync();
        await _anna.Crm.CallAsync("crm_app.company_assign", await ToAsync(company, _anna.Id));

        await _piotr.Crm.CallAsync(
            "crm_app.company_update",
            ("id", company),
            ("name", "Renamed"),
            ("country_code", "PL"),
            ("row_version", await _piotr.VersionAsync("companies", company))
        );

        Assert.Equal($"{_anna.Id} true", await ResponsibleAsync(company));
    }

    [Fact]
    public async Task OtherServicesAreNotTold()
    {
        var company = await _anna.AddCompanyAsync();
        await _anna.WinAsync(await _anna.AddLeadAsync(company));
        await using var admin = await database.OpenAsync("postgres");
        var state = $"""
            select client_version || ' ' || (select count(*) from crm.client_changes where client_id = c.id)
            from crm.companies as c where id = '{company}'
            """;
        var before = await admin.OneAsync(state);

        await _anna.Crm.CallAsync("crm_app.company_assign", await ToAsync(company, _anna.Id));

        Assert.Equal(before, await admin.OneAsync(state));
    }

    [Fact]
    public async Task TheListAndTheCountFindTheSame()
    {
        var phrase = $"{Guid.NewGuid():N}";
        foreach (var person in (Guid?[])[_anna.Id, _anna.Id, _piotr.Id, null])
        {
            var company = await _ewa.AddCompanyAsync($"{phrase} {person}");
            await _ewa.Crm.CallAsync("crm_app.company_assign", await ToAsync(company, person));
        }

        await AssertFoundAsync(2, $"responsible_id = '{_anna.Id}'", $"p_responsible_id => '{_anna.Id}'");
        await AssertFoundAsync(1, "has_responsible = false", "p_has_responsible => false");
        await AssertFoundAsync(3, "has_responsible = true", "p_has_responsible => true");
        await AssertFoundAsync(4, "true", "p_has_responsible => null");

        async Task AssertFoundAsync(int expected, string where, string argument)
        {
            Assert.Equal(
                $"{expected}",
                await _piotr.Crm.OneAsync(
                    $"select count(*)::text from crm_app.companies where name like '{phrase}%' and {where}"
                )
            );
            Assert.Equal(
                $"{expected}",
                await _piotr.Crm.OneAsync(
                    $"select total::text from crm_app.companies_count(p_q => '{phrase}', {argument})"
                )
            );
        }
    }

    private static (string Name, object? Value)[] New(Guid? person) =>
        [("name", "Acme"), ("id", null), ("responsible_id", person)];

    /// <summary>With the version that is there now.</summary>
    private async Task<(string Name, object? Value)[]> ToAsync(Guid company, Guid? person) =>
        [("id", company), ("responsible_id", person), ("row_version", await _ewa.VersionAsync("companies", company))];

    private Task<string> ResponsibleAsync(Guid company) =>
        _ewa.Crm.OneAsync(
            $"""
            select coalesce(responsible_id::text, 'nobody') || ' ' || has_responsible
            from crm_app.companies where id = '{company}'
            """
        );
}
