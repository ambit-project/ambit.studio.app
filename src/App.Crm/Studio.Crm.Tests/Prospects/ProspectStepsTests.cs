namespace Studio.Crm.Tests.Prospects;

public sealed class ProspectStepsTests(TestDatabase database) : IAsyncLifetime
{
    private SalesPerson _lena = null!;
    private SalesPerson _anna = null!;
    private SalesPerson _piotr = null!;
    private SalesPerson _ewa = null!;

    public async ValueTask InitializeAsync()
    {
        _lena = await SalesPerson.StartAsync(database, "presales");
        _anna = await SalesPerson.StartAsync(database);
        _piotr = await SalesPerson.StartAsync(database);
        _ewa = await SalesPerson.StartAsync(database, "sales_manager");
    }

    public async ValueTask DisposeAsync()
    {
        await _lena.DisposeAsync();
        await _anna.DisposeAsync();
        await _piotr.DisposeAsync();
        await _ewa.DisposeAsync();
    }

    /// <summary>Every step, so a new one cannot forget the question.</summary>
    [Fact]
    public async Task WithoutThePermissionNothingIsWritten()
    {
        await using var delivery = await SalesPerson.StartAsync(database, "delivery");
        var procedures = await _anna.Crm.RowsAsync<string>(
            """
            select format('call presales_app.%I(%s)', p.proname,
                          (select string_agg('null::' || format_type(t, null), ', ')
                           from unnest(coalesce(p.proallargtypes, p.proargtypes::oid[])) t))
            from pg_proc p where p.pronamespace = 'presales_app'::regnamespace and p.prokind = 'p' order by p.proname
            """
        );

        Assert.Equal(9, procedures.Count);
        foreach (var procedure in procedures)
        {
            await delivery.Crm.AssertRefusedAsync("U1300", procedure);
        }
        await _anna.Crm.AssertCallRefusedAsync(
            "U1300",
            null,
            "presales_app.prospect_create",
            new { name = "Oak", temperature = "hot" },
            "id"
        );
    }

    [Fact]
    public async Task PreSalesOnlyAdds()
    {
        var prospect = await _lena.AddProspectAsync();

        await _lena.AssertProspectRefusedAsync("U1300", null, "take", prospect);
        await _lena.AssertProspectRefusedAsync("U1300", null, "reject", prospect, new() { ["reason"] = "No" });
        await _lena.Crm.AssertCallRefusedAsync("U1300", null, "crm_app.company_create", new { name = "Oak" }, "id");
        Assert.Equal("new", await _lena.ProspectStateAsync(prospect));
    }

    [Fact]
    public async Task OfTwoPeopleWhoTakeAProspectTheSecondLearnsWhoWasFaster()
    {
        var prospect = await _lena.AddProspectAsync();
        var seen = new { id = prospect, row_version = await _anna.ProspectVersionAsync(prospect) };
        await using var transaction = await _anna.Crm.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await _anna.Crm.ChangeAsync("presales_app.prospect_take", seen);

        var second = Assert.ThrowsAsync<Npgsql.PostgresException>(() =>
            _piotr.Crm.ChangeAsync("presales_app.prospect_take", seen)
        );
        await database.WaitUntilBlockedAsync(_piotr.Crm);
        await transaction.CommitAsync(TestContext.Current.CancellationToken);
        var error = await second;

        var name = await _lena.Crm.OneAsync<string>(
            "select name from presales_app.people where id = @anna and can_take",
            new { anna = _anna.Id }
        );
        Assert.Equal(("U1981", $"{name} has already taken this prospect."), (error.SqlState, error.MessageText));
        Assert.Equal($"taken {_anna.Id}", await _lena.ProspectStateAsync(prospect));
    }

    [Fact]
    public async Task WhatIsTakenBelongsToOnePerson()
    {
        var prospect = await _lena.AddProspectAsync();
        await _anna.ProspectAsync("take", prospect);

        await _piotr.AssertProspectRefusedAsync("U1304", null, "release", prospect);
        await _piotr.AssertProspectRefusedAsync("U1304", null, "reject", prospect, new() { ["reason"] = "No" });
        await _piotr.AssertProspectRefusedAsync("U1304", null, "convert", prospect, new() { ["name"] = "Oak" });
        await _piotr.AssertProspectRefusedAsync(
            "U1304",
            null,
            "attach",
            prospect,
            new() { ["company_id"] = await _piotr.AddCompanyAsync() }
        );

        await _anna.ProspectAsync("release", prospect);
        Assert.Equal("new", await _lena.ProspectStateAsync(prospect));
        await _piotr.ProspectAsync("take", prospect);
        await _ewa.ProspectAsync("release", prospect);
        Assert.Equal("new", await _lena.ProspectStateAsync(prospect));
    }

    [Fact]
    public async Task AManagerGivesAProspectToSomebodyInSales()
    {
        var prospect = await _lena.AddProspectAsync();
        var toPiotr = new Dictionary<string, object?> { ["taker_id"] = _piotr.Id };

        await _anna.AssertProspectRefusedAsync("U1301", "taker_id", "assign", prospect, toPiotr);
        await _ewa.AssertProspectRefusedAsync(
            "U1023",
            "taker_id",
            "assign",
            prospect,
            new() { ["taker_id"] = _lena.Id }
        );
        await _ewa.AssertProspectRefusedAsync("U1023", "taker_id", "assign", prospect, new() { ["taker_id"] = null });
        await _ewa.ProspectAsync("assign", prospect, new() { ["taker_id"] = _anna.Id });
        await _ewa.ProspectAsync("assign", prospect, toPiotr);

        Assert.Equal($"taken {_piotr.Id}", await _lena.ProspectStateAsync(prospect));
    }

    [Fact]
    public async Task ARejectedProspectNeedsAReasonAndCanComeBack()
    {
        var prospect = await _lena.AddProspectAsync();
        await _anna.AssertProspectRefusedAsync("U1001", "reason", "reject", prospect, new() { ["reason"] = " " });
        await _anna.ProspectAsync("reject", prospect, new() { ["reason"] = "No budget" });

        await _piotr.AssertProspectRefusedAsync("U1981", null, "take", prospect);
        await _piotr.ProspectAsync("restore", prospect);

        Assert.Equal("new", await _lena.ProspectStateAsync(prospect));
        await _piotr.AssertProspectRefusedAsync("U1981", null, "restore", prospect);
    }

    [Fact]
    public async Task AnOldVersionOrAStrangeIdChangesNothing()
    {
        var prospect = await _lena.AddProspectAsync();

        await _anna.Crm.AssertCallRefusedAsync(
            "U1901",
            null,
            "presales_app.prospect_take",
            new { id = prospect, row_version = 1L }
        );
        await _anna.AssertProspectRefusedAsync("U1409", null, "take", Guid.NewGuid());
        Assert.Equal("new", await _lena.ProspectStateAsync(prospect));
    }

    [Fact]
    public async Task ATakenProspectBecomesOneCompany()
    {
        var taxId = SalesPerson.NewTaxId();
        var prospect = await _lena.AddProspectAsync();
        await _anna.AssertProspectRefusedAsync("U1981", null, "convert", prospect, new() { ["name"] = "Oak" });
        await _anna.ProspectAsync("take", prospect);

        var company = await _anna.ConvertAsync(
            prospect,
            new()
            {
                ["tax_id"] = taxId,
                ["website"] = "oak.example",
                ["phone"] = "123",
            }
        );

        Assert.Equal(
            $"Oak Ltd {taxId} https://oak.example 123 {_anna.Id}",
            await _anna.Crm.OneAsync<string>(
                "select concat_ws(' ', name, tax_id, website, phone, responsible_id) from crm_app.companies where id = @company",
                new { company }
            )
        );
        Assert.Equal(
            company,
            await _lena.Crm.OneAsync<Guid>(
                "select company_id from presales_app.prospects where id = @prospect",
                new { prospect }
            )
        );
        await _anna.AssertProspectRefusedAsync("U1981", null, "convert", prospect, new() { ["name"] = "Oak" });
        await _anna.AssertProspectRefusedAsync("U1981", null, "release", prospect);
    }

    [Fact]
    public async Task AWrongCompanyLeavesTheProspectAsItWas()
    {
        var name = $"Oak {Guid.NewGuid():N}";
        var taxId = SalesPerson.NewTaxId();
        var existing = await _anna.Crm.CreateAsync("crm_app.company_create", new { name = "Elm", tax_id = taxId });
        var prospect = await _lena.AddProspectAsync();
        await _anna.ProspectAsync("take", prospect);
        var version = await _anna.ProspectVersionAsync(prospect);

        await AssertRefusedAsync("U1062", "email", "nobody");
        await AssertRefusedAsync("U1064", "industry_code", "unknown");
        await AssertRefusedAsync("U1902", "tax_id", taxId);
        Assert.Equal(version, await _anna.ProspectVersionAsync(prospect));
        Assert.Equal(
            0,
            await _anna.Crm.OneAsync<long>("select total from crm_app.companies_count(p_q => @name)", new { name })
        );

        await _anna.AssertProspectRefusedAsync(
            "U1403",
            "company_id",
            "attach",
            prospect,
            new() { ["company_id"] = Guid.NewGuid() }
        );
        await _anna.ProspectAsync("attach", prospect, new() { ["company_id"] = existing });
        Assert.Equal($"converted {_anna.Id} company", await _lena.ProspectStateAsync(prospect));

        Task AssertRefusedAsync(string code, string field, string value) =>
            _anna.AssertProspectRefusedAsync(
                code,
                field,
                "convert",
                prospect,
                new() { ["name"] = name, [field] = value }
            );
    }

    [Fact]
    public async Task SalesSeesCompaniesThatMayBeTheSame()
    {
        var word = $"Oak{Guid.NewGuid():N}";
        var byName = await _anna.AddCompanyAsync($"{word} Poland S.A.");
        var bySite = await _anna.Crm.CreateAsync(
            "crm_app.company_create",
            new { name = "Other", website = $"http://{word}.example/pl" }
        );
        await _anna.AddCompanyAsync("Elm Sp. z o.o.");
        var prospect = await _lena.AddProspectAsync(
            new() { ["name"] = $"{word} Sp. z o.o.", ["website"] = $"www.{word}.example" }
        );

        Assert.Equal(
            [byName, bySite],
            await _anna.Crm.RowsAsync<Guid>(
                "select id from crm_app.companies_like_prospect(@prospect) order by name",
                new { prospect }
            )
        );
    }
}
