namespace Studio.Seed.Tests;

public sealed class SeedTests(SeededDatabase database)
{
    [Fact]
    public async Task TheSecondRunAddsNothing()
    {
        const string state = """
            select concat_ws(' ', (select count(*) from auth.users), (select count(*) from crm.companies),
                             (select count(*) from crm.leads), (select count(*) from crm.prospects), (select count(*) from crm.notes), (select count(*) from crm.activities),
                             (select count(*) from crm.sales_actions), (select count(*) from crm.offers), (select count(*) from jobs.tasks), (select count(*) from audit.change_log), (select count(*) from crm.client_changes), (select count(*) from delivery.clients),
                             (select count(*) from delivery.projects), (select count(*) from delivery.project_services),
                             (select count(*) from billing.charges), (select count(*) from billing.invoices), (select count(*) from billing.payments),
                             (select count(*) from marketing.requests), (select count(*) from marketing.request_status_history))
            """;
        await using var admin = await database.OpenAsync("postgres");
        var before = await admin.OneAsync<string>(state);

        var second = await database.SeedAsync();

        Assert.Equal(
            "Accounts: 9 added, 0 already there\nCompanies with leads: 64 added, 0 already there\nProspects of pre-sales: 7 added, 0 already there\n"
                + "Meetings of the team: 4 added, 0 already there\nActions of sales people: 769 added, 0 already there\nOffers: 32 added, 0 already there\nClients in delivery: 60 added, 0 already there\n"
                + "Projects with services: 29 added, 0 already there\nCharges in billing: 52 added, 0 already there\n"
                + "Invoices: 32 added, 0 already there\nRequests for marketing: 7 added, 0 already there\n",
            database.FirstOutput
        );
        Assert.Equal(
            "Accounts: 0 added, 9 already there\nCompanies with leads: 0 added, 64 already there\nProspects of pre-sales: 0 added, 7 already there\n"
                + "Meetings of the team: 0 added, 4 already there\nActions of sales people: 0 added, 769 already there\nOffers: 0 added, 32 already there\nClients in delivery: 0 added, 60 already there\n"
                + "Projects with services: 0 added, 29 already there\nCharges in billing: 0 added, 52 already there\n"
                + "Invoices: 0 added, 33 already there\nRequests for marketing: 0 added, 7 already there\n",
            second
        );
        Assert.Equal(before, await admin.OneAsync<string>(state));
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
        "a company belongs to somebody from sales with a lead there",
        """
        select c.id::text from crm.companies c
        where c.responsible_id is not null
          and not exists (select from crm.leads l where l.company_id = c.id and l.owner_id = c.responsible_id)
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
        "the history of a request has the times of its states, one after another",
        """
        select r.id::text from marketing.requests r
        cross join lateral (select array_agg(h.changed_at order by h.id) as by_id, array_agg(h.changed_at order by h.changed_at) as by_time
                            from marketing.request_status_history h where h.request_id = r.id) s
        where s.by_id <> s.by_time or s.by_id <> array(select changed_at from audit.change_log where row_id = r.id order by id)
           or r.created_at <> s.by_id[1] or r.closed_at <> s.by_id[array_upper(s.by_id, 1)]
           or r.due_on <> (select max(l.after ->> 'due_on')::date from audit.change_log l where l.row_id = r.id)
        """
    )]
    [InlineData(
        "a prospect goes forward in time, and its company was there before it was linked",
        """
        select p.id::text from crm.prospects p
        cross join lateral (select array_agg(h.changed_at order by h.id) as by_id, array_agg(h.changed_at order by h.changed_at) as by_time
                            from audit.change_log h where h.row_id = p.id) s
        left join crm.companies c on c.id = p.company_id
        where s.by_id <> s.by_time or p.created_at <> s.by_id[1] or c.created_at > s.by_id[array_upper(s.by_id, 1)]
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
        "billing has the charges of delivery",
        """
        select coalesce(d.id, b.id)::text from delivery.charges d full join billing.charges b on b.id = d.id
        where (d.net_price, d.period, d.created_at) is distinct from (b.net_price, b.period, b.charged_at)
        """
    )]
    [InlineData(
        "invoices have numbers one after another, in the order of dates",
        """
        select i.number from (
            select number, issued_on, lag(issued_on) over w as previous, row_number() over w as n
            from billing.invoices window w as (partition by kind, extract(year from issued_on) order by number)) i
        where i.issued_on < i.previous or right(i.number, 4)::integer <> i.n
        """
    )]
    [InlineData(
        "an invoice has charges only from before it",
        """
        select i.id::text from billing.invoices i join billing.invoice_lines l on l.invoice_id = i.id
        join billing.charges c on c.id = l.charge_id where c.charged_at > i.created_at + interval '12 hours'
        """
    )]
    [InlineData(
        "a month is charged when it begins",
        """
        select id::text from delivery.charges
        where upper(period) - lower(period) < 32 and lower(period) <> (created_at at time zone 'UTC')::date
        """
    )]
    [InlineData(
        "an action is between the beginning and the end of its lead",
        """
        select a.id::text from crm.sales_actions a join crm.leads l on l.id = a.lead_id
        where a.activity_id is null and (a.happened_at < l.created_at or a.happened_at > l.closed_at or a.user_id <> l.owner_id)
        """
    )]
    [InlineData(
        "actions take place in working hours",
        """
        select id::text from (select id, happened_at at time zone 'Europe/Warsaw' as at from crm.sales_actions) a
        where extract(isodow from at) > 5 or extract(hour from at) not between 8 and 17
        """
    )]
    [InlineData(
        "numbers of offers go with the time",
        """
        select o.number from (select number, created_at, lag(created_at) over (order by number) as previous from crm.offers) o
        where o.created_at < o.previous
        """
    )]
    [InlineData(
        "an offer is between the beginning and the end of its lead, and a won one closes it with its value",
        """
        select o.number from crm.offers o join crm.leads l on l.id = o.lead_id
        where o.created_at < l.created_at or o.sent_at > l.closed_at or (o.status = 'won') <> (l.stage = 'won')
           or (o.status = 'won' and o.net <> l.estimated_value)
        """
    )]
    [InlineData(
        "the history of an offer begins and ends with it",
        """
        select o.number from crm.offers o
        cross join lateral (select min(h.changed_at) as first, max(h.changed_at) as last,
                                   max(h.changed_at) filter (where h.after ->> 'status' = 'sent') as sent,
                                   max(h.after ->> 'valid_until') as valid
                            from audit.change_log h where h.row_id = o.id) h
        join crm.leads l on l.id = o.lead_id
        where h.first <> o.created_at or h.sent is distinct from o.sent_at or h.valid::date <> o.valid_until
           or (o.status = 'won' and h.last <> l.closed_at)
        """
    )]
    [InlineData(
        "every approved offer is printed with its own dates, and its PDF is ordered",
        """
        select o.number from crm.offers o left join crm.offer_documents d on d.offer_id = o.id
        where (o.status = 'draft') <> (d.id is null)
           or (d.id is not null and ((d.content ->> 'valid_until')::date <> o.valid_until
                                     or (d.content ->> 'approved_on')::date <> (d.created_at at time zone 'Europe/Warsaw')::date
                                     or not exists (select from jobs.tasks t where t.kind = 'offer_pdf' and t.subject_id = d.id)))
        """
    )]
    [InlineData(
        "nothing done is in the future",
        """
        select id::text from crm.activities where done_at > '2026-12-15 11:00+00'
        union all select id::text from crm.sales_actions where happened_at > '2026-12-15 11:00+00'
        union all select id::text from crm.notes where created_at > '2026-12-15 11:00+00'
        union all select project_id::text from delivery.project_status_history where changed_at > '2026-12-15 11:00+00'
        union all select id::text from billing.payments where greatest(created_at, received_on) > '2026-12-15 11:00+00'
        union all select id::text from crm.offers where greatest(created_at, sent_at) > '2026-12-15 11:00+00'
        union all select id::text from crm.leads where greatest(created_at, closed_at) > '2026-12-15 11:00+00'
        union all select id::text from marketing.requests where greatest(created_at, closed_at) > '2026-12-15 11:00+00'
        union all select id::text from crm.prospects where created_at > '2026-12-15 11:00+00'
        """
    )]
    [InlineData(
        "the backdating itself left no entry",
        """
        select h.id::text from audit.change_log h
        where (h.table_schema in ('crm', 'delivery', 'marketing') and h.table_name <> 'activities' or h.table_name in ('invoices', 'payments')) and h.changed_at > '2026-12-15 11:00+00'
        """
    )]
    public async Task TheStoryIsConsistent(string rule, string wrong)
    {
        await using var admin = await database.OpenAsync("postgres");
        Assert.True((await admin.RowsAsync<string>(wrong)).Count == 0, rule);
    }

    [Fact]
    public async Task EverybodyCanSignInAtOnce()
    {
        await using var admin = await database.OpenAsync("postgres");
        Assert.Equal(
            ["accountant 1", "admin 1", "delivery 1", "marketing 1", "presales 1", "sales 3", "sales_manager 1"],
            await admin.RowsAsync<string>(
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
        await using var crm = await database.OpenAsync("app");
        await using var admin = await database.OpenAsync("postgres");
        await crm.ActAsAsync(await admin.OneAsync<Guid>("select id from auth.users where login = 'ewa.lis'"));

        // The clock of the database may be later than the one of the sample.
        var months = await crm.RowsAsync<long>(
            "select won_count from crm_app.sales_by_month(2026) where month < '2026-12-01' order by month"
        );

        Assert.Equal(11, months.Count);
        Assert.DoesNotContain(0, months);
        Assert.NotEmpty(await crm.RowsAsync<Guid>("select id from crm_app.leads_without_next_step"));
        Assert.NotEmpty(
            await crm.RowsAsync<Guid>("select id from crm_app.leads where next_step_at < '2026-12-15 00:00+01'")
        );
    }

    [Fact]
    public async Task CompaniesBelongToPeopleAndSomeWait()
    {
        await using var admin = await database.OpenAsync("postgres");

        Assert.Equal(
            ["Anna Nowak", "Kasia Wrona", "Piotr Żak", "nobody"],
            await admin.RowsAsync<string>(
                """
                select coalesce(u.name, 'nobody') from crm.companies c left join auth.users u on u.id = c.responsible_id
                group by u.name having count(*) > 3 order by u.name nulls last
                """
            )
        );
    }

    [Fact]
    public async Task EachSalesPersonWorksInTheirOwnWay()
    {
        await using var crm = await database.OpenAsync("app");
        await using var admin = await database.OpenAsync("postgres");
        await crm.ActAsAsync(await admin.OneAsync<Guid>("select id from auth.users where login = 'ewa.lis'"));

        Assert.Equal(
            ["Anna Nowak mostly calls", "Kasia Wrona mostly meetings", "Piotr Żak mostly emails"],
            await crm.RowsAsync<string>(
                """
                select user_name || ' mostly ' || case greatest(calls_count, emails_count, meetings_count)
                    when calls_count then 'calls' when emails_count then 'emails' else 'meetings' end
                from crm_app.actions_by_person('2026-09-14', '2026-12-15') where total_count > 0 order by 1
                """
            )
        );
        // A week off, and only of one person.
        Assert.Equal(
            ["Kasia Wrona"],
            await crm.RowsAsync<string>(
                """
                select user_name from crm_app.actions_by_person('2026-11-09', '2026-11-15')
                where user_name <> 'Ewa Lis' and calls_count + emails_count = 0
                """
            )
        );
        Assert.Equal(
            ["Anna Nowak 5 true", "Kasia Wrona 5 true", "Piotr Żak 5 true"],
            await admin.RowsAsync<string>(
                """
                select concat_ws(' ', u.name, least(count(distinct r.company_id), 5),
                                 (select count(*) >= 2 from crm.activities a where a.assignee_id = u.id and a.done_at is null
                                  and a.starts_at between '2026-12-15 11:00+00' and '2026-12-15 23:00+01')::text)
                from auth.users u join crm.recent_companies r on r.user_id = u.id group by u.id, u.name order by 1
                """
            )
        );
    }

    /// <summary>On the day of the sample. No mail has been ordered.</summary>
    [Fact]
    public async Task OffersAreInEveryState()
    {
        await using var admin = await database.OpenAsync("postgres");

        Assert.Equal(
            ["approved", "draft", "expired", "lost", "sent", "won"],
            await admin.RowsAsync<string>(
                """
                select distinct case when status = 'sent' and valid_until < '2026-12-15' then 'expired' else status end
                from crm.offers order by 1
                """
            )
        );
        Assert.Equal(0, await admin.OneAsync<long>("select count(*) from crm.offer_mails"));
    }

    [Fact]
    public async Task DeliveryHasSomethingToShow()
    {
        await using var admin = await database.OpenAsync("postgres");

        Assert.Equal(
            ["active", "cancelled", "done", "on_hold", "planned"],
            await admin.RowsAsync<string>("select distinct status from delivery.projects order by 1")
        );
        // Late, soon and later, from the day of the sample.
        Assert.Equal(
            ["late", "later", "soon"],
            await admin.RowsAsync<string>(
                """
                select distinct case when renews_on < '2026-12-15' then 'late' when renews_on < '2026-12-29' then 'soon' else 'later' end
                from delivery.project_services where status = 'active' and renews_on is not null order by 1
                """
            )
        );
    }

    [Fact]
    public async Task BillingHasSomethingToShow()
    {
        await using var admin = await database.OpenAsync("postgres");

        // On the day of the sample. The view counts from today, so later every unpaid invoice is overdue.
        Assert.Equal(
            ["correction issued", "invoice issued", "invoice overdue", "invoice settled"],
            await admin.RowsAsync<string>(
                """
                select distinct kind || ' ' || case when status = 'overdue' and due_on >= '2026-12-15' then 'issued' else status end
                from billing_app.invoices order by 1
                """
            )
        );
        Assert.NotEmpty(await admin.RowsAsync<string>("select client_name from billing_app.waiting_clients"));
    }

    [Fact]
    public async Task ProspectsAreInEveryState()
    {
        await using var admin = await database.OpenAsync("postgres");

        Assert.Equal(
            ["converted cold", "new cold", "new hot", "rejected cold", "taken cold", "taken hot"],
            await admin.RowsAsync<string>("select distinct status || ' ' || temperature from crm.prospects order by 1")
        );
    }

    [Fact]
    public async Task MarketingHasSomethingToDo()
    {
        await using var admin = await database.OpenAsync("postgres");

        // On the day of the sample. Later more of them are late.
        Assert.Equal(
            ["cancelled", "done", "in_progress", "in_progress late", "in_review", "new"],
            await admin.RowsAsync<string>(
                """
                select distinct status || case when closed_at is null and due_on < '2026-12-15' then ' late' else '' end
                from marketing.requests order by 1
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
