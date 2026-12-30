using Npgsql;

namespace Studio.Database.Tests;

public sealed class LeadsTests(TestDatabase database) : IAsyncLifetime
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

    private static Task<List<string>> HistoryAsync(SalesPerson person, Guid lead) =>
        person.Crm.RowsAsync(
            $"select concat_ws(' > ', from_stage, to_stage) from crm_app.lead_stage_history where lead_id = '{lead}' order by id"
        );

    private async Task MoveAsync(Guid lead, string stage, long version) =>
        await _anna.Crm.CallAsync(
            "crm_app.lead_change_stage",
            ("id", lead),
            ("stage", stage),
            ("row_version", version)
        );

    [Fact]
    public async Task ALeadOfAnotherPersonDoesNotExist()
    {
        var lead = await _anna.AddLeadAsync();
        await _anna.Crm.CallAsync(
            "crm_app.activity_create",
            ("kind", "call"),
            ("title", "Call"),
            ("starts_at", DateTime.UtcNow),
            ("id", null),
            ("lead_id", lead)
        );
        var version = await _anna.VersionAsync("leads", lead);
        string[] queries =
        [
            $"select id::text from crm_app.leads where id = '{lead}'",
            $"select id::text from crm_app.leads_without_next_step where id = '{lead}'",
            $"select id::text from crm_app.lead_stage_history where lead_id = '{lead}'",
            $"select id::text from crm_app.lead_changes where lead_id = '{lead}'",
            $"select id::text from crm_app.activities where lead_id = '{lead}'",
            $"select id::text from crm_app.calendar(current_date - 1, current_date + 1) where lead_id = '{lead}'",
            $"select 'x' from crm_app.leads_count(p_owner_id => '{_anna.Id}') where total > 0",
        ];
        (string Name, object? Value)[] key = [("id", lead), ("row_version", version)];

        foreach (var query in queries)
        {
            Assert.Empty(await _piotr.Crm.RowsAsync(query));
        }
        await _piotr.Crm.AssertCallRefusedAsync("U1402", null, "crm_app.lead_win", key);
        await _piotr.Crm.AssertCallRefusedAsync("U1402", null, "crm_app.lead_reopen", key);
        await _piotr.Crm.AssertCallRefusedAsync("U1402", null, "crm_app.lead_lose", [.. key, ("reason", "x")]);
        await _piotr.Crm.AssertCallRefusedAsync(
            "U1402",
            null,
            "crm_app.lead_change_stage",
            [.. key, ("stage", "offer")]
        );
        await _piotr.Crm.AssertCallRefusedAsync(
            "U1402",
            null,
            "crm_app.lead_update",
            [.. key, ("title", "x"), ("estimated_value", 1m), ("currency_code", "PLN")]
        );
        await _piotr.Crm.AssertCallRefusedAsync(
            "U1034",
            "lead_id",
            "crm_app.activity_create",
            ("kind", "call"),
            ("title", "Call"),
            ("starts_at", DateTime.UtcNow),
            ("id", null),
            ("lead_id", lead)
        );
        Assert.Equal(version, await _anna.VersionAsync("leads", lead));
        Assert.Equal(version, await _ewa.VersionAsync("leads", lead));
    }

    [Fact]
    public async Task AWonLeadMakesTheCompanyAClientOnce()
    {
        var company = await _anna.AddCompanyAsync();
        await _anna.WinAsync(await _anna.AddLeadAsync(company));
        await _anna.WinAsync(await _anna.AddLeadAsync(company));

        Assert.Equal(
            $"{company}",
            await _piotr.Crm.OneAsync($"select id::text from crm_app.clients where id = '{company}'")
        );
        await using var admin = await database.OpenAsync("postgres");
        Assert.Equal(
            "1",
            await admin.OneAsync($"select version::text from crm.client_changes where client_id = '{company}'")
        );
    }

    [Fact]
    public async Task TwoSalesAtTheSameMomentMakeOneClient()
    {
        var company = await _anna.AddCompanyAsync();
        var first = await _anna.AddLeadAsync(company);
        var second = await _piotr.AddLeadAsync(company);

        await using var transaction = await _anna.Crm.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await _anna.WinAsync(first);
        var waiting = _piotr.WinAsync(second);
        await WaitUntilBlockedAsync(_piotr.Crm);
        await transaction.CommitAsync(TestContext.Current.CancellationToken);
        await waiting;

        await using var admin = await database.OpenAsync("postgres");
        Assert.Equal(
            "1",
            await admin.OneAsync($"select count(*)::text from crm.client_changes where client_id = '{company}'")
        );
    }

    /// <summary>The database says when somebody waits, so the test does not guess the time.</summary>
    private async Task WaitUntilBlockedAsync(NpgsqlConnection connection)
    {
        await using var admin = await database.OpenAsync("postgres");
        while (await admin.OneAsync($"select cardinality(pg_blocking_pids({connection.ProcessID}))::text") == "0")
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }
    }

    [Fact]
    public async Task AClosedLeadStaysAsItIs()
    {
        var lead = await _ewa.AddLeadAsync();
        await _ewa.WinAsync(lead);
        (string Name, object? Value)[] key = [("id", lead), ("row_version", await _ewa.VersionAsync("leads", lead))];

        await _ewa.Crm.AssertCallRefusedAsync("U1911", null, "crm_app.lead_win", key);
        await _ewa.Crm.AssertCallRefusedAsync("U1911", null, "crm_app.lead_lose", [.. key, ("reason", "x")]);
        await _ewa.Crm.AssertCallRefusedAsync("U1911", null, "crm_app.lead_change_stage", [.. key, ("stage", "new")]);
        await _ewa.Crm.AssertCallRefusedAsync("U1911", null, "crm_app.lead_assign", [.. key, ("owner_id", _anna.Id)]);
        await _ewa.Crm.AssertCallRefusedAsync(
            "U1911",
            null,
            "crm_app.lead_update",
            [.. key, ("title", "x"), ("estimated_value", 1m), ("currency_code", "PLN")]
        );
        Assert.Equal("won", await _ewa.StageAsync(lead));
    }

    [Fact]
    public async Task ReopeningReturnsToTheStageBeforeAndKeepsTheClient()
    {
        var company = await _anna.AddCompanyAsync();
        var lead = await _anna.AddLeadAsync(company);
        await _anna.Crm.AssertCallRefusedAsync(
            "U1914",
            null,
            "crm_app.lead_reopen",
            ("id", lead),
            ("row_version", await _anna.VersionAsync("leads", lead))
        );
        await MoveAsync(lead, "contacted", await _anna.VersionAsync("leads", lead));
        await _anna.WinAsync(lead);

        var reopened = await _anna.Crm.CallAsync(
            "crm_app.lead_reopen",
            ("id", lead),
            ("row_version", await _anna.VersionAsync("leads", lead))
        );

        Assert.Equal(await _anna.VersionAsync("leads", lead), reopened["p_row_version"]);
        Assert.Equal(["new", "new > contacted", "contacted > won", "won > contacted"], await HistoryAsync(_anna, lead));
        Assert.Single(await _anna.Crm.RowsAsync($"select name from crm_app.clients where id = '{company}'"));
    }

    [Fact]
    public async Task LosingNeedsAReason()
    {
        var lead = await _anna.AddLeadAsync();
        (string Name, object? Value)[] key = [("id", lead), ("row_version", await _anna.VersionAsync("leads", lead))];

        await _anna.Crm.AssertCallRefusedAsync("U1021", "reason", "crm_app.lead_lose", [.. key, ("reason", " ")]);
        await _anna.Crm.CallAsync("crm_app.lead_lose", [.. key, ("reason", "Too expensive")]);

        Assert.Equal(
            "lost, Too expensive",
            await _anna.Crm.OneAsync($"select stage || ', ' || lost_reason from crm_app.leads where id = '{lead}'")
        );
    }

    [Fact]
    public async Task AStageChangesOnlyBetweenOpenOnes()
    {
        var lead = await _anna.AddLeadAsync();
        var version = await _anna.VersionAsync("leads", lead);
        foreach (var stage in (string?[])["won", "lost", "other", null])
        {
            await _anna.Crm.AssertCallRefusedAsync(
                "U1027",
                "stage",
                "crm_app.lead_change_stage",
                ("id", lead),
                ("stage", stage),
                ("row_version", version)
            );
        }

        await MoveAsync(lead, "new", version);
        await MoveAsync(lead, "offer", version);

        Assert.Equal(["new", "new > offer"], await HistoryAsync(_anna, lead));
        await _anna.Crm.AssertCallRefusedAsync(
            "U1901",
            null,
            "crm_app.lead_win",
            ("id", lead),
            ("row_version", version)
        );
    }

    [Theory]
    [InlineData(-1.0, "PLN", "U1024", "estimated_value")]
    [InlineData(1e15, "PLN", "U1024", "estimated_value")]
    [InlineData(1.0, "GBP", "U1025", "currency_code")]
    public async Task AValueHasItsLimits(double value, string currency, string code, string column) =>
        await _anna.Crm.AssertCallRefusedAsync(
            code,
            column,
            "crm_app.lead_create",
            ("company_id", await _anna.AddCompanyAsync()),
            ("title", "X"),
            ("estimated_value", (decimal)value),
            ("id", null),
            ("currency_code", currency)
        );

    [Fact]
    public async Task OnlyAManagerGivesALeadToSomebodyElse()
    {
        var lead = await _anna.AddLeadAsync();
        await _anna.Crm.CallAsync(
            "crm_app.activity_create",
            ("kind", "follow_up"),
            ("title", "Ask again"),
            ("starts_at", DateTime.UtcNow.AddDays(1)),
            ("id", null),
            ("lead_id", lead)
        );
        var delivery = await database.AddPersonAsync(["delivery"]);
        (string Name, object? Value)[] key = [("id", lead), ("row_version", await _anna.VersionAsync("leads", lead))];

        await _anna.Crm.AssertCallRefusedAsync("U1301", null, "crm_app.lead_assign", [.. key, ("owner_id", _piotr.Id)]);
        await _anna.Crm.AssertCallRefusedAsync(
            "U1301",
            "owner_id",
            "crm_app.lead_create",
            ("company_id", await _anna.AddCompanyAsync()),
            ("title", "X"),
            ("estimated_value", 1m),
            ("id", null),
            ("owner_id", _piotr.Id)
        );
        await _ewa.Crm.AssertCallRefusedAsync(
            "U1023",
            "owner_id",
            "crm_app.lead_assign",
            [.. key, ("owner_id", delivery.Id)]
        );
        await _ewa.Crm.CallAsync("crm_app.lead_assign", [.. key, ("owner_id", _piotr.Id)]);

        Assert.Empty(await _anna.Crm.RowsAsync($"select title from crm_app.leads where id = '{lead}'"));
        Assert.Equal(
            $"{_piotr.Id}",
            await _piotr.Crm.OneAsync($"select assignee_id::text from crm_app.activities where lead_id = '{lead}'")
        );
    }

    [Fact]
    public async Task WithoutThePermissionNothingIsWritten()
    {
        await using var delivery = await SalesPerson.StartAsync(database, "delivery");
        var lead = await _anna.AddLeadAsync();
        // Every procedure of the CRM, so a new one cannot forget the question.
        var procedures = await _anna.Crm.RowsAsync(
            """
            select format('call crm_app.%I(%s)', p.proname,
                          (select string_agg('null::' || format_type(t, null), ', ')
                           from unnest(coalesce(p.proallargtypes, p.proargtypes::oid[])) t))
            from pg_proc p where p.pronamespace = 'crm_app'::regnamespace and p.prokind = 'p' order by p.proname
            """
        );

        Assert.Equal(18, procedures.Count);
        foreach (var procedure in procedures)
        {
            await delivery.Crm.AssertRefusedAsync("U1300", procedure);
        }
        Assert.Equal("new", await _anna.StageAsync(lead));
    }
}
