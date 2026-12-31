namespace Studio.Crm.Tests.Leads;

/// <summary>The searched text is in a table without a policy, so these check that nobody finds more than they may see.</summary>
public sealed class LeadSearchTests(TestDatabase database) : IAsyncLifetime
{
    private readonly string _mark = Guid.NewGuid().ToString("N");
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
    public async Task ALeadIsFoundOnlyByThoseWhoSeeIt()
    {
        var byTitle = await AddAsync($"Shop {_mark}");
        var byCompany = await _anna.AddLeadAsync(await _anna.AddCompanyAsync($"Firm {_mark}"));

        await AssertFoundAsync(_anna, _mark, byTitle, byCompany);
        await AssertFoundAsync(_ewa, _mark, byTitle, byCompany);
        await AssertFoundAsync(_piotr, _mark);
        Assert.Equal(
            0,
            await _piotr.Crm.OneAsync<long>(
                "select total from crm_app.leads_count(@phrase, @anna)",
                new { phrase = _mark, anna = _anna.Id }
            )
        );
    }

    [Fact]
    public async Task ALeadGivenToSomebodyElseIsFoundByThem()
    {
        var lead = await AddAsync($"Shop {_mark}");

        await _ewa.Crm.CallAsync(
            "crm_app.lead_assign",
            new
            {
                id = lead,
                row_version = await _ewa.VersionAsync("leads", lead),
                owner_id = _piotr.Id,
            }
        );

        await AssertFoundAsync(_anna, _mark);
        await AssertFoundAsync(_piotr, _mark, lead);
    }

    [Fact]
    public async Task ANewTitleIsFoundAtOnceAndTheOldOneIsNot()
    {
        var lead = await AddAsync($"Before {_mark}");

        await _anna.Crm.ChangeAsync(
            "crm_app.lead_update",
            new
            {
                id = lead,
                row_version = await _anna.VersionAsync("leads", lead),
                title = $"After {_mark}",
                estimated_value = 1m,
                currency_code = "PLN",
            }
        );

        await AssertFoundAsync(_anna, $"After {_mark}", lead);
        await AssertFoundAsync(_anna, $"Before {_mark}");
    }

    /// <summary>The person who changes the name does not see the lead, and its text has to change anyway.</summary>
    [Fact]
    public async Task ANewNameOfACompanyIsFoundAlsoInTheLeadsOfOthers()
    {
        var company = await _anna.AddCompanyAsync($"Before {_mark}");
        var lead = await _anna.AddLeadAsync(company);

        await _piotr.Crm.ChangeAsync(
            "crm_app.company_update",
            new
            {
                id = company,
                row_version = await _piotr.VersionAsync("companies", company),
                name = $"After {_mark}",
                country_code = "PL",
            }
        );

        await AssertFoundAsync(_anna, $"After {_mark}", lead);
        await AssertFoundAsync(_anna, $"Before {_mark}");
    }

    /// <summary>One adds a lead while another changes the name of its company and has not finished yet.</summary>
    [Fact]
    public async Task ALeadAddedDuringAChangeOfTheNameHasTheNewOne()
    {
        var company = await _anna.AddCompanyAsync($"Before {_mark}");
        await using var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync(_anna.Id);
        await using var renaming = await admin.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await admin.ExecuteAsync(
            "update crm.companies set name = @name where id = @company",
            new { name = $"After {_mark}", company }
        );

        var adding = _anna.AddLeadAsync(company);
        await Task.Delay(300, TestContext.Current.CancellationToken);
        Assert.False(adding.IsCompleted);
        await renaming.CommitAsync(TestContext.Current.CancellationToken);

        await AssertFoundAsync(_anna, $"After {_mark}", await adding);
    }

    [Fact]
    public async Task InASearchTheSpecialCharactersMeanThemselves()
    {
        var lead = await AddAsync($"100% {_mark}");
        await AddAsync($"100x {_mark}");

        await AssertFoundAsync(_anna, $"0% {_mark}", lead);
        await AssertFoundAsync(_anna, $"0_ {_mark}");
    }

    [Fact]
    public async Task ADeletedLeadLeavesNoText()
    {
        await using var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync(_anna.Id);
        await using var transaction = await admin.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await admin.ExecuteAsync(
            """
            with firm as (insert into crm.companies (name, created_by) values (@mark, uuidv7()) returning id)
            insert into crm.leads (company_id, title, owner_id, estimated_value, currency_code)
            select id, 'Lead', uuidv7(), 1, 'PLN' from firm
            """,
            new { mark = _mark }
        );
        Assert.Equal(1, await TextsAsync());

        await admin.ExecuteAsync(
            "delete from crm.leads where company_id = (select id from crm.companies where name = @mark)",
            new { mark = _mark }
        );
        Assert.Equal(0, await TextsAsync());

        Task<long> TextsAsync() =>
            admin.OneAsync<long>(
                "select count(*) from crm.lead_search where company_name = @mark",
                new { mark = _mark }
            );
    }

    [Fact]
    public async Task TheServiceCannotReadTheTextsWithoutTheLeads()
    {
        var refused = await Assert.ThrowsAsync<Npgsql.PostgresException>(() =>
            _ewa.Crm.OneAsync<long>("select count(*) from crm.lead_search")
        );
        Assert.Equal(Npgsql.PostgresErrorCodes.InsufficientPrivilege, refused.SqlState);
    }

    /// <summary>As the service asks, through the view. The rows are never committed.</summary>
    [Theory]
    [InlineData("search_text ilike '%zażółć%'", "ix_lead_search_text")]
    [InlineData("owner_id = '00000000-0000-7000-8000-000000000001'", "ix_leads_owner_created")]
    public async Task AListUsesTheIndex(string condition, string index)
    {
        await using var admin = await database.OpenAsync("postgres");
        await using var transaction = await admin.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await admin.ExecuteAsync(
            """
            -- Without triggers, and without a lock that others would wait for.
            set local session_replication_role = replica;
            insert into crm.companies (id, name, created_by) values ('00000000-0000-7000-8000-000000000009', 'Firm', uuidv7());
            insert into crm.leads (company_id, title, owner_id, estimated_value, currency_code, created_at)
            select '00000000-0000-7000-8000-000000000009', case i when 7 then 'Zażółć' else md5(i::text) end,
                   ('00000000-0000-7000-8000-' || lpad((i % 200)::text, 12, '0'))::uuid, 1, 'PLN', now() - i * interval '1 minute'
            from generate_series(1, 20000) i;
            insert into crm.lead_search (lead_id, company_id, title, company_name)
            select id, company_id, title, 'Firm' from crm.leads where company_id = '00000000-0000-7000-8000-000000000009';
            -- As autovacuum does. New rows wait in a list that every search would have to read.
            select gin_clean_pending_list('crm.ix_lead_search_text');
            analyze crm.leads, crm.lead_search;
            set local role app;
            """
        );

        var plan = await admin.RowsAsync<string>(
            $"explain select * from crm_app.leads where {condition} order by created_at desc, id desc limit 51"
        );
        Assert.Contains(index, string.Join('\n', plan));
    }

    private async Task<Guid> AddAsync(string title) =>
        await _anna.Crm.CreateAsync(
            "crm_app.lead_create",
            new
            {
                company_id = await _anna.AddCompanyAsync(),
                title,
                estimated_value = 1m,
            }
        );

    /// <summary>The list as the host asks for it, and its count.</summary>
    private static async Task AssertFoundAsync(SalesPerson person, string phrase, params Guid[] leads)
    {
        var pattern = $"%{phrase.Replace("%", "\\%").Replace("_", "\\_")}%";
        Assert.Equal(
            leads.Order(),
            (
                await person.Crm.RowsAsync<Guid>(
                    "select id from crm_app.leads where search_text ilike @pattern",
                    new { pattern }
                )
            ).Order()
        );
        Assert.Equal(
            leads.Length,
            await person.Crm.OneAsync<long>("select total from crm_app.leads_count(@phrase)", new { phrase })
        );
    }
}
