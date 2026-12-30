namespace Studio.Seed.Tests;

public sealed class SeedTests(SeededDatabase database)
{
    [Fact]
    public async Task TheSecondRunAddsNothing()
    {
        const string state = """
            select concat_ws(' ', (select count(*) from auth.users), (select count(*) from crm.companies),
                             (select count(*) from crm.leads), (select count(*) from crm.notes), (select count(*) from crm.activities),
                             (select count(*) from audit.change_log), (select count(*) from crm.client_changes), (select count(*) from delivery.clients),
                             (select count(*) from delivery.projects), (select count(*) from delivery.project_services))
            """;
        await using var admin = await database.OpenAsync("postgres");
        var before = await admin.OneAsync(state);

        var second = await database.SeedAsync();

        Assert.Equal(
            "Accounts: 7 added, 0 already there\nCompanies with leads: 64 added, 0 already there\n"
                + "Meetings of the team: 4 added, 0 already there\nClients in delivery: 60 added, 0 already there\n"
                + "Projects with services: 29 added, 0 already there\n",
            database.FirstOutput
        );
        Assert.Equal(
            "Accounts: 0 added, 7 already there\nCompanies with leads: 0 added, 64 already there\n"
                + "Meetings of the team: 0 added, 4 already there\nClients in delivery: 0 added, 60 already there\n"
                + "Projects with services: 0 added, 29 already there\n",
            second
        );
        Assert.Equal(before, await admin.OneAsync(state));
    }

    /// <summary>Each query returns the rows that are wrong.</summary>
    [Theory]
    [InlineData(
        "the lead is closed when its last stage says",
        """
        select l.id::text from crm.leads l
        cross join lateral (select h.changed_at, h.to_stage from crm.lead_stage_history h
                            where h.lead_id = l.id order by h.id desc limit 1) last
        where last.to_stage <> l.stage or (l.closed_at is not null and l.closed_at <> last.changed_at)
        """
    )]
    [InlineData(
        "stages go forward in time",
        """
        select h.lead_id::text from (
            select lead_id, changed_at, lag(changed_at) over (partition by lead_id order by id) as previous
            from crm.lead_stage_history) h
        where h.changed_at < h.previous
        """
    )]
    [InlineData(
        "the history of changes has the times of the stages",
        """
        select l.id::text from crm.leads l
        where array(select changed_at from audit.change_log where row_id = l.id order by id)
              <> array(select changed_at from crm.lead_stage_history where lead_id = l.id order by id)
        """
    )]
    [InlineData(
        "the time inside of the entry is the time of closing",
        """
        select l.id::text from crm.leads l join audit.change_log h on h.row_id = l.id
        where (h.after ->> 'closed_at')::timestamptz <> l.closed_at
        """
    )]
    [InlineData(
        "a company is a client since its first sale",
        """
        select c.id::text from crm.companies c
        where c.client_since is distinct from (
            select min(l.closed_at) from crm.leads l where l.company_id = c.id and l.stage = 'won')
        """
    )]
    [InlineData(
        "nothing has happened before its company was there",
        """
        select l.id::text from crm.leads l join crm.companies c on c.id = l.company_id where l.created_at < c.created_at
        """
    )]
    [InlineData(
        "delivery has the clients of the CRM",
        """
        select coalesce(c.id, d.id)::text from (select * from crm.companies where client_since is not null) c
        full join delivery.clients d on d.id = c.id
        where (c.name, c.client_version) is distinct from (d.name, d.version)
        """
    )]
    [InlineData(
        "the history of a project has the times of its states",
        """
        select p.id::text from delivery.projects p
        where array(select changed_at from audit.change_log where row_id = p.id order by id)
              <> array(select changed_at from delivery.project_status_history where project_id = p.id order by id)
           or p.created_at <> (select min(changed_at) from delivery.project_status_history where project_id = p.id)
           or p.status <> (select to_status from delivery.project_status_history where project_id = p.id order by id desc limit 1)
        """
    )]
    [InlineData(
        "finished work and each paid period are charged, and nothing else",
        """
        select s.id::text from delivery.project_services s
        full join delivery.charges c on c.service_id = s.id
        where (c.id is not null) <> (case when s.billing = 'one_time' then s.status = 'finished' else true end)
           or c.created_at > '2026-12-15 11:00+00'
        """
    )]
    [InlineData(
        "codes of projects go with the time",
        """
        select p.code from (select code, created_at, lag(created_at) over (order by code) as previous from delivery.projects) p
        where p.created_at < p.previous
        """
    )]
    [InlineData(
        "nothing done is in the future",
        """
        select id::text from crm.activities where done_at > '2026-12-15 11:00+00'
        union all select id::text from crm.notes where created_at > '2026-12-15 11:00+00'
        union all select project_id::text from delivery.project_status_history where changed_at > '2026-12-15 11:00+00'
        union all select id::text from crm.leads where greatest(created_at, closed_at) > '2026-12-15 11:00+00'
        """
    )]
    [InlineData(
        "the backdating itself left no entry",
        """
        select h.id::text from audit.change_log h
        where h.table_schema in ('crm', 'delivery') and h.table_name <> 'activities' and h.changed_at > '2026-12-15 11:00+00'
        """
    )]
    public async Task TheStoryIsConsistent(string rule, string wrong)
    {
        await using var admin = await database.OpenAsync("postgres");
        Assert.True((await admin.RowsAsync(wrong)).Count == 0, rule);
    }

    [Fact]
    public async Task EverybodyCanSignInAtOnce()
    {
        await using var admin = await database.OpenAsync("postgres");
        Assert.Equal(
            ["accountant 1", "admin 1", "delivery 1", "sales 3", "sales_manager 1"],
            await admin.RowsAsync(
                """
                select r.role || ' ' || count(*) from auth.users u join auth.user_roles r on r.user_id = u.id
                where not u.must_change_password and u.is_active group by r.role order by r.role collate "C"
                """
            )
        );
    }

    [Fact]
    public async Task TheReportHasSomethingToShow()
    {
        await using var crm = await database.OpenAsync("studio_crm");
        await using var admin = await database.OpenAsync("postgres");
        await crm.ActAsAsync(
            Guid.Parse(await admin.OneAsync("select id::text from auth.users where login = 'ewa.lis'"))
        );

        // The clock of the database may be later than the one of the sample.
        var months = await crm.RowsAsync(
            "select won_count::text from crm_app.sales_by_month(2026) where month < '2026-12-01' order by month"
        );

        Assert.Equal(11, months.Count);
        Assert.DoesNotContain("0", months);
        Assert.NotEmpty(await crm.RowsAsync("select id::text from crm_app.leads_without_next_step"));
        Assert.NotEmpty(
            await crm.RowsAsync("select id::text from crm_app.leads where next_step_at < '2026-12-15 00:00+01'")
        );
    }

    [Fact]
    public async Task DeliveryHasSomethingToShow()
    {
        await using var admin = await database.OpenAsync("postgres");

        Assert.Equal(
            ["active", "cancelled", "done", "on_hold", "planned"],
            await admin.RowsAsync("select distinct status::text from delivery.projects order by 1")
        );
        // Late, soon and later, from the day of the sample.
        Assert.Equal(
            ["late", "later", "soon"],
            await admin.RowsAsync(
                """
                select distinct case when renews_on < '2026-12-15' then 'late' when renews_on < '2026-12-29' then 'soon' else 'later' end
                from delivery.project_services where status = 'active' and renews_on is not null order by 1
                """
            )
        );
    }

    [Fact]
    public async Task WithoutAPasswordItDoesNothing()
    {
        await using var errors = new StringWriter();

        // The tests run without the settings of the program.
        var exitCode = await SeedApp.RunAsync(SeedSettings.FromEnvironment, TextWriter.Null, errors);

        Assert.Equal(1, exitCode);
        Assert.Equal("Missing setting STUDIO_SEED_PASSWORD.", errors.ToString().Trim());
    }

    [Fact]
    public void TheSettingsDoNotPrintThePasswords() =>
        Assert.Equal("SeedSettings", new SeedSettings("Password=x", "y").ToString());
}
