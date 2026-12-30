namespace Studio.Crm.Tests.Actions;

public sealed class ActionsTests(TestDatabase database) : IAsyncLifetime
{
    private SalesPerson _anna = null!;

    public async ValueTask InitializeAsync() => _anna = await SalesPerson.StartAsync(database);

    public ValueTask DisposeAsync() => _anna.DisposeAsync();

    [Fact]
    public async Task AnActionHasAKnownKindARecentTimeAndACompany()
    {
        var company = await _anna.AddCompanyAsync();

        await RefusedAsync("U1035", "kind", "task", ("company_id", company));
        await RefusedAsync("U1035", "kind", null, ("company_id", company));
        await RefusedAsync("U1001", "company_id", "call");
        await RefusedAsync("U1026", "company_id", "call", ("company_id", Guid.NewGuid()));
        await RefusedAsync("U1034", "lead_id", "call", ("company_id", company), ("lead_id", Guid.NewGuid()));
        await RefusedAsync("U1036", "happened_at", "call", At(company, DateTime.UtcNow.AddMinutes(1)));
        await RefusedAsync("U1036", "happened_at", "call", At(company, DateTime.UtcNow.AddDays(-7).AddMinutes(-1)));
        await _anna.LogAsync("email", At(company, DateTime.UtcNow.AddDays(-7).AddMinutes(1)));
    }

    [Fact]
    public async Task TheCompanyComesFromTheLead()
    {
        var lead = await _anna.AddLeadAsync(await _anna.AddCompanyAsync("Of the lead"));

        var action = await _anna.LogAsync(
            "call",
            ("company_id", await _anna.AddCompanyAsync()),
            ("lead_id", lead),
            ("comment", "  Wants an offer ")
        );

        Assert.Equal(
            "call, Of the lead, A new page, Wants an offer",
            await _anna.Crm.OneAsync(
                $"""
                select concat_ws(', ', kind, company_name, lead_title, comment) from crm_app.sales_actions
                where id = '{action}' and user_id = '{_anna.Id}' and happened_at = created_at
                """
            )
        );
    }

    [Fact]
    public async Task ActionsAreSeenByWhoDidThemWhoOwnsTheLeadAndManagers()
    {
        await using var piotr = await SalesPerson.StartAsync(database);
        await using var ewa = await SalesPerson.StartAsync(database, "sales_manager");
        var lead = await _anna.AddLeadAsync();
        await piotr.Crm.AssertCallRefusedAsync(
            "U1034",
            "lead_id",
            "crm_app.action_log",
            ("kind", "call"),
            ("id", null),
            ("lead_id", lead)
        );

        var annas = await _anna.LogAsync("call", ("lead_id", lead));
        var ewasOfLead = await ewa.LogAsync("call", ("lead_id", lead));
        var ewas = await ewa.LogAsync("call", ("company_id", await _anna.AddCompanyAsync()));

        var sql = $"""
            select id::text from crm_app.sales_actions where id in ('{annas}', '{ewasOfLead}', '{ewas}') order by created_at
            """;
        Assert.Equal([$"{annas}", $"{ewasOfLead}"], await _anna.Crm.RowsAsync(sql));
        Assert.Empty(await piotr.Crm.RowsAsync(sql));
        Assert.Equal([$"{annas}", $"{ewasOfLead}", $"{ewas}"], await ewa.Crm.RowsAsync(sql));
    }

    [Fact]
    public async Task AMistakeIsTakenBackOnTheSameDayOrByAManager()
    {
        await using var ewa = await SalesPerson.StartAsync(database, "sales_manager");
        await using var admin = await database.OpenAsync("postgres");
        await admin.ActAsAsync(_anna.Id);
        var lead = await _anna.AddLeadAsync();
        var today = await _anna.LogAsync("call", ("lead_id", lead));
        var old = await _anna.LogAsync("call", ("lead_id", lead));
        var ewas = await ewa.LogAsync("call", ("lead_id", lead));
        const string startOfDay = "date_trunc('day', now() at time zone 'Europe/Warsaw') at time zone 'Europe/Warsaw'";
        await MoveAsync(today, startOfDay);
        await MoveAsync(old, $"{startOfDay} - interval '1 second'");
        Assert.Equal(
            [$"{old} false", $"{today} true", $"{ewas} false"],
            await _anna.Crm.RowsAsync(
                $"select concat_ws(' ', id, can_delete::text) from crm_app.sales_actions where lead_id = '{lead}' order by created_at"
            )
        );

        await _anna.Crm.AssertCallRefusedAsync("U1915", null, "crm_app.action_delete", ("id", old));
        await _anna.Crm.AssertCallRefusedAsync("U1302", null, "crm_app.action_delete", ("id", ewas));
        await _anna.Crm.CallAsync("crm_app.action_delete", ("id", today));
        await _anna.Crm.AssertCallRefusedAsync("U1407", null, "crm_app.action_delete", ("id", today));
        await ewa.Crm.CallAsync("crm_app.action_delete", ("id", old));

        Assert.Equal(
            [$"{_anna.Id} added", $"{_anna.Id} deleted"],
            await admin.RowsAsync(
                $"""
                select actor_id || case when before = '{"{}"}' then ' added' else ' deleted' end from audit.change_log
                where table_name = 'sales_actions' and row_id = '{today}' and (before = '{"{}"}' or after = '{"{}"}') order by id
                """
            )
        );

        Task MoveAsync(Guid action, string time) =>
            admin.ExecuteAsync(
                $"update crm.sales_actions set happened_at = {time}, created_at = {time} where id = '{action}'"
            );
    }

    [Fact]
    public async Task SuggestedCompaniesAreThoseWorkedWithAndThenTheNewest()
    {
        await using var admin = await database.OpenAsync("postgres");
        await using var piotr = await SalesPerson.StartAsync(database);
        var companies = new List<Guid>();
        for (var i = 0; i < 6; i++)
        {
            companies.Add(await _anna.AddCompanyAsync());
            await _anna.Crm.CallAsync("crm_app.company_choose", ("company_id", companies[i]));
        }
        await _anna.LogAsync("email", ("company_id", companies[1]));

        int[] latest = [1, 5, 4, 3, 2];
        Assert.Equal(
            latest.Select(i => $"{companies[i]}"),
            await _anna.Crm.RowsAsync("select id::text from crm_app.companies_recent(5)")
        );
        // Nobody has worked with these. The newest is first for somebody who has not worked with any.
        var newest = await _anna.AddCompanyAsync();
        await admin.ExecuteAsync(
            $"update crm.companies set created_at = now() + interval '1 day' where id = '{newest}'"
        );
        Assert.Equal($"{newest}", await piotr.Crm.OneAsync("select id::text from crm_app.companies_recent(1)"));
        var anna = await _anna.Crm.RowsAsync("select id::text from crm_app.companies_recent(7)");
        Assert.Equal($"{newest}", anna[6]);
        Assert.InRange((await piotr.Crm.RowsAsync("select id::text from crm_app.companies_recent()")).Count, 7, 25);
        await _anna.Crm.AssertCallRefusedAsync(
            "U1026",
            "company_id",
            "crm_app.company_choose",
            ("company_id", Guid.NewGuid())
        );
        await _anna.Crm.AssertCallRefusedAsync("U1001", "company_id", "crm_app.company_choose", ("company_id", null));
    }

    private static (string, object?)[] At(Guid company, DateTime time) =>
        [("company_id", company), ("happened_at", time)];

    private Task RefusedAsync(string code, string column, string? kind, params (string Name, object? Value)[] more) =>
        _anna.Crm.AssertCallRefusedAsync(code, column, "crm_app.action_log", [("kind", kind), ("id", null), .. more]);
}
