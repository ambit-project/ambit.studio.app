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

        var company = await _anna.Crm.CreateAsync("crm_app.company_create", New(_anna.Id));

        Assert.Equal($"{_anna.Id} true", await ResponsibleAsync(company));
        await _anna.Crm.AssertCallRefusedAsync(
            "U1301",
            "responsible_id",
            "crm_app.company_create",
            New(_piotr.Id),
            "id"
        );
        await _ewa.Crm.CreateAsync("crm_app.company_create", New(_piotr.Id));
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

        var taken = await _anna.Crm.ChangeAsync("crm_app.company_assign", await ToAsync(company, _anna.Id));

        Assert.Equal(await _anna.VersionAsync("companies", company), taken);
        Assert.Equal($"{_anna.Id} true", await ResponsibleAsync(company));
        await _anna.Crm.AssertCallRefusedAsync(
            "U1301",
            "responsible_id",
            "crm_app.company_assign",
            await ToAsync(company, _piotr.Id)
        );
        await _anna.Crm.ChangeAsync("crm_app.company_assign", await ToAsync(company, null));
        Assert.Equal("nobody false", await ResponsibleAsync(company));
    }

    [Fact]
    public async Task ASalesPersonDoesNotTouchTheCompanyOfAnother()
    {
        var company = await _anna.AddCompanyAsync();
        await _anna.Crm.ChangeAsync("crm_app.company_assign", await ToAsync(company, _anna.Id));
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
            await _ewa.Crm.ChangeAsync("crm_app.company_assign", await ToAsync(company, person));
            Assert.Equal(person is null ? "nobody false" : $"{person} true", await ResponsibleAsync(company));
        }
    }

    [Fact]
    public async Task ACompanyIsOnlyForSomebodyWhoWorksInSales()
    {
        var delivery = await database.AddPersonAsync(["delivery"]);
        var blocked = await database.AddPersonAsync(["sales"]);
        var company = await _anna.AddCompanyAsync();
        await _ewa.Crm.ChangeAsync("crm_app.company_assign", await ToAsync(company, blocked.Id));
        var free = await _anna.AddCompanyAsync();
        await using var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync(_ewa.Id);
        await admin.ExecuteAsync("update auth.users set is_active = false where id = @id", new { id = blocked.Id });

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
        await _ewa.Crm.ChangeAsync("crm_app.company_assign", await ToAsync(company, _piotr.Id));
        Assert.Equal($"{_piotr.Id} true", await ResponsibleAsync(company));
    }

    [Fact]
    public async Task OfTwoPeopleWhoTakeACompanyTheSecondIsRefused()
    {
        var company = await _ewa.AddCompanyAsync();
        var version = await _ewa.VersionAsync("companies", company);
        await using var transaction = await _anna.Crm.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await _anna.Crm.ChangeAsync("crm_app.company_assign", To(_anna.Id));

        // Waits for the lock of the first one.
        var second = _piotr.Crm.AssertCallRefusedAsync("U1901", null, "crm_app.company_assign", To(_piotr.Id));
        await transaction.CommitAsync(TestContext.Current.CancellationToken);
        await second;

        Assert.Equal($"{_anna.Id} true", await ResponsibleAsync(company));

        object To(Guid person) =>
            new
            {
                id = company,
                responsible_id = person,
                row_version = version,
            };
    }

    [Fact]
    public async Task TheSamePersonAgainLeavesNoTrace()
    {
        var company = await _anna.AddCompanyAsync();
        await _anna.Crm.ChangeAsync("crm_app.company_assign", await ToAsync(company, _anna.Id));
        var version = await _anna.VersionAsync("companies", company);

        await _anna.Crm.ChangeAsync("crm_app.company_assign", await ToAsync(company, _anna.Id));

        Assert.Equal(version, await _anna.VersionAsync("companies", company));
        Assert.Equal(
            $$"""{"responsible_id": null} -> {"responsible_id": "{{_anna.Id}}"}""",
            await _anna.Crm.OneAsync<string>(
                """
                select string_agg(format('%s -> %s', before, after), ', ' order by id) from crm_app.company_changes
                where company_id = @company and before <> '{}'
                """,
                new { company }
            )
        );
    }

    [Fact]
    public async Task AChangeOfAnotherFieldKeepsThePerson()
    {
        var company = await _anna.AddCompanyAsync();
        await _anna.Crm.ChangeAsync("crm_app.company_assign", await ToAsync(company, _anna.Id));

        await _piotr.Crm.ChangeAsync(
            "crm_app.company_update",
            new
            {
                id = company,
                name = "Renamed",
                country_code = "PL",
                row_version = await _piotr.VersionAsync("companies", company),
            }
        );

        Assert.Equal($"{_anna.Id} true", await ResponsibleAsync(company));
    }

    [Fact]
    public async Task OtherServicesAreNotTold()
    {
        var company = await _anna.AddCompanyAsync();
        await _anna.WinAsync(await _anna.AddLeadAsync(company));
        await using var admin = await database.OpenAsync("postgres");
        var before = await StateAsync();

        await _anna.Crm.ChangeAsync("crm_app.company_assign", await ToAsync(company, _anna.Id));

        Assert.Equal(before, await StateAsync());

        Task<string> StateAsync() =>
            admin.OneAsync<string>(
                """
                select client_version || ' ' || (select count(*) from crm.client_changes where client_id = c.id)
                from crm.companies as c where id = @company
                """,
                new { company }
            );
    }

    [Fact]
    public async Task TheListAndTheCountFindTheSame()
    {
        var phrase = $"{Guid.NewGuid():N}";
        foreach (var person in (Guid?[])[_anna.Id, _anna.Id, _piotr.Id, null])
        {
            var company = await _ewa.AddCompanyAsync($"{phrase} {person}");
            await _ewa.Crm.ChangeAsync("crm_app.company_assign", await ToAsync(company, person));
        }

        await AssertFoundAsync(2, "responsible_id = @anna", "p_responsible_id => @anna");
        await AssertFoundAsync(1, "has_responsible = false", "p_has_responsible => false");
        await AssertFoundAsync(3, "has_responsible = true", "p_has_responsible => true");
        await AssertFoundAsync(4, "true", "p_has_responsible => null");

        async Task AssertFoundAsync(int expected, string where, string argument)
        {
            var sought = new { phrase, anna = _anna.Id };
            Assert.Equal(
                expected,
                await _piotr.Crm.OneAsync<long>(
                    $"select count(*) from crm_app.companies where name like @phrase || '%' and {where}",
                    sought
                )
            );
            Assert.Equal(
                expected,
                await _piotr.Crm.OneAsync<long>(
                    $"select total from crm_app.companies_count(p_q => @phrase, {argument})",
                    sought
                )
            );
        }
    }

    private static object New(Guid? person) => new { name = "Acme", responsible_id = person };

    /// <summary>With the version that is there now.</summary>
    private async Task<object> ToAsync(Guid company, Guid? person) =>
        new
        {
            id = company,
            responsible_id = person,
            row_version = await _ewa.VersionAsync("companies", company),
        };

    private Task<string> ResponsibleAsync(Guid company) =>
        _ewa.Crm.OneAsync<string>(
            """
            select coalesce(responsible_id::text, 'nobody') || ' ' || has_responsible
            from crm_app.companies where id = @company
            """,
            new { company }
        );
}
