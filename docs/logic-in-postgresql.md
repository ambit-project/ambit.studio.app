# Logic in PostgreSQL

In Ambit Studio the rules live in the database. A write goes through a procedure, a read through a view or a function, and the API is
made from the catalog. This guide walks through the real code, line by line, and compares it with an ORM such as EF Core or JPA.
To see the whole way from an SQL file to a button first, read [How it works](how-it-works.md).

The code below comes from [`db/changelog`](../db/changelog). The comments in it were added for this guide, so they explain more than those
in the source.

- [The way of a request](#the-way-of-a-request)
- [Functions and procedures](#functions-and-procedures)
- [Anatomy of a procedure](#anatomy-of-a-procedure)
- [Locks and versions](#locks-and-versions)
- [Who sees which row](#who-sees-which-row)
- [The history of changes](#the-history-of-changes)
- [Tables as the last defence](#tables-as-the-last-defence)
- [A list from a view](#a-list-from-a-view)
- [Searching a list](#searching-a-list)
- [A report in one query](#a-report-in-one-query)
- [A queue without a broker](#a-queue-without-a-broker)
- [A queue with a broker](#a-queue-with-a-broker)
- [Numbers without gaps](#numbers-without-gaps)
- [Errors that reach the form](#errors-that-reach-the-form)
- [Compared with an ORM](#compared-with-an-orm)
- [What it costs](#what-it-costs)
- [When to choose what](#when-to-choose-what)

## The way of a request

```mermaid
flowchart LR
  B[Browser] --> H[Service<br/>one generic host]
  subgraph PostgreSQL
    direction LR
    P[crm_app<br/>views, functions, procedures] --> R[row-level security<br/>and triggers] --> T[(crm<br/>tables)]
  end
  H --> P
```

For each request the service opens a transaction, says who is asking, calls one object of the database, and commits. In SQL, winning a lead
looks like this:

```sql
begin;
-- true = only for this transaction, so nothing is left in the connection for the next person.
select set_config('app.actor_id', '0198…', true);
-- The arguments go by name. The answer is the new version of the row.
call crm_app.lead_win(p_id => '0199…', p_row_version => 4711);
commit;
```

The schemas say what is public:

| Schema | What is there | Who can use it |
|---|---|---|
| `auth`, `crm`, `delivery`, `billing`, `jobs` | tables and helper functions | only the owner, never a service |
| `crm_app`, `presales_app`, `delivery_app`, `billing_app`, `marketing_app`, `audit_app`, `jobs_app` | views, functions and procedures that become endpoints | the services |
| those with `_internal` and `_feed`, such as `auth_internal` and `crm_feed` | what one part gives another, without an endpoint | what has its own `grant`: the services |
| `audit` | the history of changes, written by a trigger | each area reads it in its views, and `audit_app` shows all of it |

A service signs in with a role that has no rights to tables. Even SQL that somebody managed to inject cannot run `delete from crm.leads`.

> **The limit of this protection:** the service itself sets `app.actor_id`. A service that was taken over can act as somebody else, but
> still only through the views, functions and procedures it was given.

## Functions and procedures

A function in PostgreSQL can change data too. "Functions read, procedures write" is a convention, not a rule of the database.

| | Function | Procedure |
|---|---|---|
| Called | inside a query: `select f(x)` | as a statement of its own: `call p(x)` |
| Gives back | a value, a row or a table | nothing, except `out` and `inout` parameters |
| In `where`, `join`, a trigger, a policy | yes | no |
| `commit` inside | no, it belongs to the transaction of the caller | yes, with restrictions |

What a function may do is said by its volatility:

- `volatile`, the default: it may change data.
- `stable`: it only reads. An `update` written directly in it is an error. It can still call a `volatile` function that writes.
- `immutable`: the result depends only on the arguments, as in `crm.clean_tax_id`.

**The convention here:** in `crm_app` and `delivery_app` a procedure is something a person does and becomes a `POST`, while a function only
reads and becomes a `GET`. The host adds a guard: it runs each `GET` in a read-only transaction, so there even a hidden write fails.

Functions that write exist, but outside those schemas, for a reason:

- `crm_feed.client_changes_take` marks rows and returns them at once. A procedure cannot conveniently return a set of rows.
- `crm.lead_move` is a step shared by several procedures, and it returns the new version.
- `audit.log_change` runs in a trigger, and a trigger can only call a function.

No procedure here uses `commit`. The service commits, so the whole operation succeeds or none of it does.

## Anatomy of a procedure

Winning a lead closes it, makes its company a client, and tells the other services about the new client. This is the whole operation:

Source: [`crm_app.lead_win.sql`](../db/changelog/crm/procedures/leads/crm_app.lead_win.sql)

```sql
-- inout: the version that the person has seen comes in, and the version after the change goes out.
create or replace procedure crm_app.lead_win(p_id uuid, inout p_row_version bigint)
    language plpgsql
    -- Runs with the rights of the owner of the procedure (app_owner), not of the service that calls it.
    -- This is why the service needs no rights to the tables.
    security definer
    -- Where names without a schema are looked up. Fixed, because otherwise the caller could put an object of their own
    -- in the way and have it run with the rights of the owner. All our tables are therefore written with a schema.
    set search_path = pg_catalog, pg_temp
as $$
declare
    -- A variable with the same columns as a row of the table.
    v_lead crm.leads;
begin
    -- 1. May this person do it? Raises U1300 (HTTP 403) when not. "perform" calls a function and ignores its result.
    perform auth_internal.require_permission('leads.manage');
    -- 2. Locks the row, and refuses when it does not exist, was changed in the meantime or is already closed.
    v_lead := crm.open_lead_lock(p_id, p_row_version);
    -- 3. Changes the stage and writes it to the history of stages.
    p_row_version := crm.lead_move(v_lead, 'won');

    -- 4. The company becomes a client, but only the first time.
    update crm.companies
    set client_since = now(), client_version = 1
    -- Two leads of one company won at the same moment meet here. The second update waits for the first transaction,
    -- checks the condition again, finds client_since already filled, and changes nothing.
    where id = v_lead.company_id and client_since is null;
    -- 5. A message for each of the other services, in the same transaction. "found" says whether the update changed a row.
    if found then
        perform crm.client_changed(v_lead.company_id);
    end if;
end
$$;
```

Nothing asks first "is it already a client?", and nothing is tried again. The condition in the `update` decides, and the lock of the row puts two people in
order.

The shared step that changes a stage:

Source: [`crm.lead_move.sql`](../db/changelog/crm/functions/leads/crm.lead_move.sql)

```sql
-- Takes the whole row as it was before the change, so it knows the previous stage without asking again.
create or replace function crm.lead_move(p_lead crm.leads, p_stage text, p_lost_reason text default null) returns bigint
    language plpgsql
    -- No "security definer": only procedures that already run as the owner call it.
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_row_version bigint;
begin
    update crm.leads
    set stage = p_stage,
        -- Without a reason this clears the old one, e.g. when a lost lead is opened again.
        lost_reason = p_lost_reason,
        -- A "case" without "else" gives null, so an open stage has no date of closing.
        closed_at = case when p_stage in ('won', 'lost') then now() end
    where id = p_lead.id;
    insert into crm.lead_stage_history (lead_id, from_stage, to_stage, actor_id)
    values (p_lead.id, p_lead.stage, p_stage, auth_internal.actor_id());
    -- A mail with an offer that still waits for the worker must not go to a client whose lead is closed.
    if p_stage in ('won', 'lost') then
        perform crm.offer_mails_withdraw(p_lead.id);
    end if;

    -- The update made a new version of the row. The screen needs it for the next change.
    select l.xmin::text::bigint into v_row_version from crm.leads as l where l.id = p_lead.id;
    return v_row_version;
end
$$;
```

The procedures in `crm_app` and `delivery_app` are built from the same steps, and each uses those it needs: permission, checks of fields,
lock and version, an early end when nothing has changed, write, new version. A procedure that creates a row, for example, has nothing to lock.

## Locks and versions

Two people open the same lead and both save. The second one must not silently overwrite the first.

Source: [`crm.lead_lock.sql`](../db/changelog/crm/functions/leads/crm.lead_lock.sql)

```sql
create or replace function crm.lead_lock(p_id uuid, p_row_version bigint) returns crm.leads
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_lead crm.leads;
    v_row_version bigint;
begin
    -- xmin is a hidden column that each table has: the id of the transaction that wrote this version of the row.
    -- It changes with each update by itself, so the table needs no version column.
    -- Its type cannot be cast to a number directly, hence the way through text.
    -- "for update" locks the row until the end of the transaction. Whoever else wants to change it waits here.
    select l.xmin::text::bigint into v_row_version from crm.leads as l where l.id = p_id for update;
    -- "found" is set by the last query. A lead hidden by row-level security is also not found,
    -- so the answer does not reveal that it exists.
    if not found then
        raise exception 'This lead does not exist.' using errcode = 'U1402';
    end if;
    -- "is distinct from" is <> that also works with null: a missing version is refused, not let through.
    if v_row_version is distinct from p_row_version then
        raise exception 'Someone changed this lead in the meantime. Reload it and try again.' using errcode = 'U1901';
    end if;
    -- The row is locked, so this reads exactly the version that was just checked.
    select l.* into v_lead from crm.leads as l where l.id = p_id;
    return v_lead;
end
$$;
```

Two protections work together here:

- **The version** catches a change made while the form was open, maybe minutes ago.
- **The lock** covers the moment of saving. Between the check and the write nobody else can get in.

The order of locks matters as well. A service belongs to a project, and some operations change both:

Source: [`delivery.active_service_lock.sql`](../db/changelog/delivery/functions/services/delivery.active_service_lock.sql)

```sql
    -- The project first, as everywhere, so two people never wait for each other.
    -- If one operation locked the project and then the service, and another did it the other way round, each could hold
    -- what the other needs. PostgreSQL would end one of them with a deadlock error.
    -- "perform 1" because only the lock is needed, not the data.
    perform 1
    from delivery.projects as p
    where p.id = (select t.project_id from delivery.project_services as t where t.id = p_id)
    for update;
```

## Who sees which row

A sales person sees their own leads, a manager sees all of them. That is a policy on the table, not a condition repeated in queries.

Source: [`20261230-02-create-leads.sql`](../db/changelog/crm/tables/20261230-02-create-leads.sql)

```sql
-- From now on a query returns only the rows that a policy allows.
alter table crm.leads enable row level security;
-- The owner of a table normally skips its policies. Our views and procedures run as the owner,
-- so without "force" the policy would do nothing.
alter table crm.leads force row level security;
create policy leads_visible on crm.leads
    -- "using" is asked about existing rows: when reading, and to find the rows to update or delete.
    -- A function inside (select …) is called once for the whole query. Without it, it could run once for each row.
    using (owner_id = (select auth_internal.actor_id()) or (select auth_internal.has_permission('leads.all')))
    -- "with check" is asked about new and changed rows. It allows everything, because whether a lead may be given
    -- to somebody else is decided by the procedures.
    with check (true);
```

The person comes from the transaction:

Source: [`auth_internal.actor_id.sql`](../db/changelog/auth/functions/auth_internal.actor_id.sql)

```sql
    -- The "true" means: null instead of an error when the setting does not exist.
    -- nullif turns an empty text, which is not a uuid, into null as well.
    select nullif(current_setting('app.actor_id', true), '')::uuid
```

One policy covers the list, a single lead, the dashboard, the sales report, the history and every procedure. A new view gets it without a
line of code.

There is a trap: PostgreSQL may not run `ILIKE` on a protected table before its policy, so a trigram index is not used there. The
texts to find a lead by are therefore in a table of their own, without a policy, which only the views and functions of the owner read.
[Searching with row-level security](search-with-rls.md) shows how, and what it costs.

## The history of changes

One function writes the history of every followed table.

Source: [`audit.log_change.sql`](../db/changelog/audit/functions/audit.log_change.sql)

```sql
create or replace function audit.log_change() returns trigger
    language plpgsql
    -- Runs as the owner, because a service has no rights to this table. Nobody can add a false entry by hand.
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    -- tg_argv are the arguments given in "create trigger". The first names the column with the id.
    -- "old" is the row before, "new" the row after. An insert has no old row, and a delete has no new one.
    -- As jsonb the row can be handled without knowing its columns, so one function is enough for all tables.
    v_row_id uuid  := to_jsonb(coalesce(new, old)) ->> tg_argv[0];
    -- jsonb minus an array of texts removes those keys: the columns without history.
    v_before jsonb := coalesce(to_jsonb(old) - tg_argv, '{}');
    v_after  jsonb := coalesce(to_jsonb(new) - tg_argv, '{}');
    v_actor_id uuid := auth_internal.actor_id();
begin
    if tg_op = 'UPDATE' then
        -- jsonb_each makes a row of each column. Only those with a different value stay,
        -- and jsonb_object_agg puts them back together, once with the old values and once with the new ones.
        select coalesce(jsonb_object_agg(key, value), '{}'), coalesce(jsonb_object_agg(key, v_after -> key), '{}')
        into v_before, v_after
        from jsonb_each(v_before)
        where value is distinct from v_after -> key;

        -- Only columns without history have changed.
        if v_after = '{}' then
            return null;
        end if;
    end if;

    -- A change by nobody is an error in the program, and it undoes the change itself.
    if v_actor_id is null then
        raise exception 'No actor in this transaction.' using errcode = 'U0001';
    end if;
    -- tg_table_schema and tg_table_name say which table called the trigger.
    insert into audit.change_log (table_schema, table_name, row_id, before, after, actor_id)
    values (tg_table_schema, tg_table_name, v_row_id, v_before, v_after, v_actor_id);
    -- The result of an "after" trigger is ignored.
    return null;
end
$$;
```

A table joins the history with a few lines:

Source: [`auth.users_log.sql`](../db/changelog/auth/triggers/auth.users_log.sql)

```sql
create or replace trigger users_log
    -- "after": the row is already saved, so the history describes what really happened.
    after insert or update or delete on auth.users
    -- The id first, then the columns that are left out. The hash of a password must never get into the history.
    for each row execute function audit.log_change('id', 'password_hash', 'created_at');
```

What one click changed is not written anywhere, and it does not have to be. `now()` is the time at which the transaction began, so all entries
of one transaction have the same `changed_at`:

Source: [`audit_app.operation.sql`](../db/changelog/audit/functions/audit_app.operation.sql)

```sql
    select c.changed_at, c.actor_id into v_changed_at, v_actor_id from audit_app.changes as c where c.id = p_change_id;
```

Everything of the same person with the same time is one operation. This works also for entries from before there was such a page. Two
transactions of one person could begin in the same microsecond, and then they would be shown as one.

The trigger lists what is **left out**, not what is followed. A new column has history by itself, and forgetting about it gives too much
history rather than too little. So that no secret slips in, a test compares the followed columns with
[`followed-columns.json`](../db/followed-columns.json).

## Tables as the last defence

Procedures give a good message. Constraints make sure that wrong data cannot exist, even when a procedure has a mistake.

Source: [`20261230-02-create-leads.sql`](../db/changelog/crm/tables/20261230-02-create-leads.sql)

```sql
    -- Comparing two conditions means "both or neither": a closed lead has a date, and an open one has none.
    constraint ck_leads_closed check ((stage in ('won', 'lost')) = (closed_at is not null)),
    -- A lost lead has a reason, and no other lead has one.
    constraint ck_leads_lost_reason check ((stage = 'lost') = (lost_reason is not null))
```

Indexes can be just as precise:

```sql
-- "where": only won leads are in the index, so it stays small.
-- "include": columns that are carried along, so the report may not have to open the table at all.
create index ix_leads_won on crm.leads (closed_at) include (owner_id, estimated_value, currency_code) where stage = 'won';
```

## A list from a view

Source: [`crm_app.leads.sql`](../db/changelog/crm/views/leads/crm_app.leads.sql)

```sql
create or replace view crm_app.leads as
select l.id, l.title, l.company_id, c.name as company_name, l.owner_id, p.name as owner_name, l.stage,
       l.estimated_value, l.currency_code, l.lost_reason, l.closed_at, l.created_at,
       (
           -- The nearest open activity. A partial index on (lead_id, starts_at) where done_at is null makes it cheap.
           select min(a.starts_at) from crm.activities as a where a.lead_id = l.id and a.done_at is null
       ) as next_step_at,
       -- The version that the procedures ask for.
       l.xmin::text::bigint as row_version
from crm.leads as l
join crm.companies as c on c.id = l.company_id
-- "left join": a lead stays on the list even when its owner cannot be found.
left join auth_internal.people as p on p.id = l.owner_id;
-- The host reads this comment, and gives the list a parameter ?q= that searches in this column.
comment on column crm_app.leads.company_name is '@search';
```

The view becomes `GET /api/crm/leads` and `GET /api/crm/leads/{id}`. The screen gets what it shows in one query, and row-level security has
already removed the leads of others.

## Searching a list

A person types a part of a name, and the list shows what has it. This takes three things in the database, and no code.

**1. The extension `pg_trgm`,** once for the whole database. It cuts a text into pieces of three characters, called trigrams.

Source: [`20261230-02-create-extensions.sql`](../db/changelog/schemas/20261230-02-create-extensions.sql)

```sql
create schema extensions;
create extension pg_trgm with schema extensions;
```

**2. An index of these pieces.** An ordinary index is sorted from the first letter, so it cannot find a phrase in the middle.

Source: [`20261230-01-create-companies.sql`](../db/changelog/crm/tables/20261230-01-create-companies.sql)

```sql
create index ix_companies_search on crm.companies
    -- For each piece "gin" keeps the rows that have it. "gin_trgm_ops" says that the pieces are trigrams.
    using gin (name extensions.gin_trgm_ops, tax_id extensions.gin_trgm_ops);
```

**3. A comment on each column of the view to search in.**

Source: [`crm_app.companies.sql`](../db/changelog/crm/views/companies/crm_app.companies.sql)

```sql
comment on column crm_app.companies.name is '@search';
comment on column crm_app.companies.tax_id is '@search';
```

Now `GET /api/crm/companies?q=hotel` finds a company by a part of its name or of its tax number, in capital or small letters. The host adds
this to the query:

```sql
-- $1 is '%hotel%'. A % or _ typed by the person is only a character.
where (name ilike $1 or tax_id ilike $1)
```

Polish letters have to be typed: `lodz` does not find `Łódź`.

### When the index helps

Measured on PostgreSQL 18.7 with 200,000 companies, sorted by name, the first page of 50:

| What is asked | How PostgreSQL does it | Time |
|---|---|---|
| a rare phrase | the trigram index | under 0.1 ms |
| a phrase that many names have | goes along the index on `(name, id)` until the page is full | 0.3 ms |
| two characters | reads the whole table, because two characters are less than a trigram | 38 ms |
| a rare phrase, and one searched column is not in an index | reads the whole table | 54 ms |
| a rare phrase, in a table with row-level security | reads the whole table | 41 ms |

- **All the searched columns need the index, or it is not used.** `q` joins them with `or`, so PostgreSQL would have to read the whole table for
  the one that is missing.
- **A table with a policy cannot use it,** as said in [Who sees which row](#who-sees-which-row). Search in a table without one.
  Leads do so, and [Searching with row-level security](search-with-rls.md) measures four ways around it.
- **A small table does not need it.** Reading a few thousand rows is fast, and each index makes writing slower. In this example only companies,
  leads and the copies of clients have one. Projects, offers, invoices and payments are searched without it. Add one when a list grows and
  `explain (analyze)` shows that the whole table is read.

[`CompanySearchTests`](../src/App.Crm/Studio.Crm.Tests/Companies/CompanySearchTests.cs) and
[`LeadSearchTests`](../src/App.Crm/Studio.Crm.Tests/Leads/LeadSearchTests.cs) check that the searches of companies and of leads use their
indexes.

## A report in one query

`sales_by_month` gives each month of a year with the change from the previous month, the sum since January and the average of three months.

Source: [`crm_app.sales_by_month.sql`](../db/changelog/crm/functions/reports/crm_app.sales_by_month.sql)

```sql
    with asked as (
        -- The current month in Poland, and the year kept within reasonable limits.
        select date_trunc('month', now() at time zone 'Europe/Warsaw') as this_month,
               greatest(2000, least(p_year, 2100)) as year
    ), sold as (
        -- Won leads, one row for each month that had any. A lead won on 31 December at 23:30 in Warsaw
        -- belongs to December, although in UTC the hour is different.
        select date_trunc('month', l.closed_at at time zone 'Europe/Warsaw') as month,
               count(*) as won_count,
               sum(l.estimated_value) as won_value
        from asked as q
        join crm.leads as l
          -- The limits are turned into moments, and the column is left alone, so the index on closed_at can be used.
          on l.closed_at >= make_date(q.year - 1, 11, 1)::timestamp at time zone 'Europe/Warsaw'
         and l.closed_at < make_date(q.year + 1, 1, 1)::timestamp at time zone 'Europe/Warsaw'
        where l.stage = 'won' and l.currency_code = p_currency
        group by 1
    ), months as (
        -- A calendar: every month exists, also one without sales. Without it, lag() would compare March with January.
        -- It starts in November, because the average of January needs two months before it.
        select m.month, m.month < q.this_month as is_finished,
               coalesce(s.won_count, 0) as won_count, coalesce(s.won_value, 0) as won_value
        from asked as q
        -- "lateral" lets generate_series use the year from "asked".
        cross join lateral generate_series(
            make_date(q.year - 1, 11, 1)::timestamp,
            -- Months that have not come yet are not shown.
            least(make_date(q.year, 12, 1)::timestamp, q.this_month),
            interval '1 month'
        ) as m (month)
        left join sold as s on s.month = m.month
    ), compared as (
        -- Window functions look at other rows without joining them into one.
        select m.*,
               -- The value from the row before.
               lag(m.won_value) over by_month as previous_value,
               -- Without explicit limits: from the start of the partition to this row. The partition is a year,
               -- so the sum starts again in January.
               sum(m.won_value) over (partition by extract(year from m.month) order by m.month) as year_to_date,
               -- This month and the two before it.
               avg(m.won_value) over (by_month rows between 2 preceding and current row) as average_3_months
        from months as m
        -- A name for a window that is used more than once.
        window by_month as (order by m.month)
    )
    select c.month::date, c.won_count, c.won_value, c.previous_value,
           c.won_value - c.previous_value,
           -- nullif turns zero into null, and dividing by null gives null instead of an error:
           -- after a month without sales there is no percentage.
           round((c.won_value - c.previous_value) * 100 / nullif(c.previous_value, 0), 1),
           c.year_to_date, round(c.average_3_months, 2), c.is_finished
    from compared as c
    -- November and December of the year before were needed only for the calculations.
    join asked as q on extract(year from c.month) = q.year
    order by c.month
```

Nothing here mentions who is asking. Row-level security works inside the function too, so a sales person gets their own sales and a manager
those of the company.

## A queue without a broker

Delivery has its own copy of clients. The CRM writes changes to `crm.client_changes`, and delivery takes them in portions. Billing has another
copy, with the tax number and the address, and its own rows in the same table, so a service that does not work never stops the other.

Source: [`crm_feed.client_changes_take.sql`](../db/changelog/crm/functions/feed/crm_feed.client_changes_take.sql)

```sql
    update crm.client_changes as c
    set taken_at = now()
    where c.id in (
        select w.id from crm.client_changes as w
        where w.consumer = 'delivery' and w.taken_at is null
        order by w.id
        limit p_limit
        -- "for update" keeps the chosen rows for this transaction. "skip locked" passes over rows that another copy
        -- of the service is just taking, instead of waiting for them.
        for update skip locked
    )
    -- Marks the rows and returns them in one statement.
    returning c.client_id, c.version, c.name::text, c.is_active
```

Source: [`delivery_internal.client_apply.sql`](../db/changelog/delivery/procedures/clients/delivery_internal.client_apply.sql)

```sql
    insert into delivery.clients as c (id, name, is_active, version)
    values (p_client_id, p_name, p_is_active, p_version)
    -- The client is already here: update it. "excluded" is the row that could not be inserted.
    on conflict (id) do update set name = excluded.name, is_active = excluded.is_active, version = excluded.version
    -- But only with a newer version. The same change again, or an older one that comes late, does nothing.
    where c.version < excluded.version
```

Taking and applying are one transaction. When delivery fails halfway, the mark `taken_at` disappears together with the rest, and the change
is taken again. This is possible because the services share one database. With two databases one transaction could not cover both, and an
outbox like the one below would be needed.

## A queue with a broker

Drawing a PDF or sending a mail is different: it takes long, and it talks to something outside of the database. There the table is an
**outbox**. The procedure writes the task in its own transaction, and only later somebody tells the broker.

Source: [`jobs.task_enqueue.sql`](../db/changelog/jobs/functions/jobs.task_enqueue.sql)

- **Without an outbox** the program would save the offer and then send a message. When it dies in between, the offer is approved and nobody
  draws it. The other way round, a message goes out about an offer that was never saved.
- **With it** the task exists exactly when the offer is approved. A loop in the worker takes the tasks with `skip locked`, as above, sends their
  numbers to RabbitMQ, and marks them after RabbitMQ has confirmed.
- **The broker keeps no state.** What is done, what failed and when to try again is in `jobs.tasks`, so a lost or repeated message does no harm.

How the worker does it is in [Work in the background](example.md#work-in-the-background). When to choose which:

| Situation | Choice |
|---|---|
| Both sides use the same database, and the work is only SQL | a table and `skip locked`. One transaction, nothing else to run |
| The work is short, rare, and a delay of a few seconds is fine | also a table: the worker can ask it directly |
| The work takes long, and must not hold a transaction | a table with a state of each task, and an outbox when there is a broker |
| Many workers, separate queues for slow and quick work, a start without asking every moment | a broker behind an outbox |
| Another system, with its own database, has to learn about a change | an outbox and a broker, or an outbox and HTTP |

A broker is one more server to run, watch and update. Ambit Studio is small enough to work without it, and has it to show how the two fit
together.

## Numbers without gaps

Projects have codes such as `P-2027-001`.

Source: [`delivery.next_project_code.sql`](../db/changelog/delivery/functions/projects/delivery.next_project_code.sql)

```sql
    -- The first project of a year inserts the row. Each next one finds it, and adds one.
    insert into delivery.project_numbers as n (year, last_number)
    values (v_year, 1)
    on conflict (year) do update set last_number = n.last_number + 1
    returning last_number into v_number;
    -- At least three digits. After 999 the number simply gets longer.
    return format('P-%s-%s', v_year, lpad(v_number::text, greatest(3, length(v_number::text)), '0'));
```

A sequence would be faster, but it does not give a number back when a transaction fails. Here the row stays locked until the end of the
transaction, so the next project waits a moment and no number is missing.

Invoices use the same idea, with one more condition: a date earlier than the last one updates no row, and the procedure refuses.
Source: [`billing.next_invoice_number.sql`](../db/changelog/billing/functions/invoices/billing.next_invoice_number.sql)

## Payments without saved balances

Which invoices are paid follows from invoices and payments, so it is not written anywhere. A payment that was a mistake or a correction of an
old invoice needs no repair of other rows.

Source: [`billing.invoice_balances.sql`](../db/changelog/billing/functions/reports/billing.invoice_balances.sql)

```sql
    ), queue as (
        -- How much has to be paid before this invoice gets anything.
        select y.*, sum(y.gross) over (partition by y.client_id, y.currency_code order by y.due_on, y.id) - y.gross as earlier
        from payable as y
    )
    select q.id, q.client_id, q.currency_code::text, q.due_on, q.gross,
           least(q.gross, greatest(0, coalesce(r.total, 0) - q.earlier))
```

A client has invoices for 100 and 50 and has paid 120. The first gets `least(100, 120 - 0)`, so 100. The second gets
`least(50, 120 - 100)`, so 20. The price of this: nobody can say that a payment was for the second one.

## Errors that reach the form

Source: [`crm.clean_text.sql`](../db/changelog/crm/functions/crm.clean_text.sql)

```sql
    -- "column" is not used by PostgreSQL here. It tells the form which field to mark.
    if v_value is null and p_missing is not null then
        raise exception '%', p_missing using errcode = 'U1001', column = p_column;
    end if;
```

The host turns the code into a status, and the column into the name of a field:

| Code | HTTP | Example |
|---|---|---|
| `U13xx` | 403 | no permission |
| `U14xx` | 404 | the lead does not exist, or is not visible |
| `U19xx` | 409 | somebody changed the row in the meantime, or this value is taken |
| other `U1xxx` | 400 | a wrong field: `{ "errors": { "taxId": ["…"] } }` |

An exception ends the transaction, so after a refusal nothing has changed.

## Compared with an ORM

The database is better at guarding data. An ORM is more comfortable to work with, and easier to move to another database.

| | Logic in PostgreSQL | EF Core | JPA / Hibernate |
|---|---|---|---|
| Rules | a procedure next to the data | a service or an entity in C# | a service or an entity in Java |
| A new operation | an SQL file and a test, then the client is generated | endpoint, DTO, service, mapping, test | controller, DTO, service, mapping, test |
| Which rows are visible | row-level security | [query filters][ef-filters], which code can switch off | [`@Filter`][hibernate], by default not when loading by key |
| History of changes | a trigger, for every write | own code around `SaveChanges` | [Envers][hibernate], without bulk operations |
| Changing many rows | a plain `update`, with history | [`ExecuteUpdate`][ef-bulk], outside the change tracker | HQL, by default without changing `@Version` |
| Version of a row | `xmin` | a concurrency token, [also `xmin`][npgsql] | `@Version` |
| Locking a row | `for update` | SQL written by hand | `PESSIMISTIC_WRITE` |
| Window functions | yes | [through extensions][ef-extensions] | in HQL yes, in JPQL no |
| A misspelled column | in PL/pgSQL found when it runs | found by the compiler, in LINQ | usually found at start or when it runs |
| Test of a rule | needs a real PostgreSQL | a unit test is enough | a unit test is enough |
| Another database engine | the logic is written again | another provider, and corrections | another dialect, and corrections |

Row-level security and triggers also work under an ORM, so the two can be mixed.

## What it costs

- **Repetition.** `lead_lock`, `company_lock`, `contact_lock` and `project_lock` differ in little more than the name of the table.
- **Filters in two places.** A new filter of a list goes to the view and to the function that counts. A test guards this, not a compiler.
- **Changed parameters.** `create or replace` with other parameters makes a second object next to the first. The file has to drop the old one.
- **One error at a time.** `raise exception` stops at the first wrong field. A form with three mistakes shows them one after another.
- **Mistakes found late.** When a PL/pgSQL function is created, its syntax is checked, but not the names of tables and columns. Each
  procedure needs a test.
- **The view is the API.** Renaming a column in `crm_app` breaks the front end.
- **Discipline.** Every `security definer` routine needs a fixed `search_path`. Forgetting it is a security hole.
- **One database.** The rules use its processor, and it is harder to scale than a service. And the logic stays with PostgreSQL.

## When to choose what

| Situation | Choice |
|---|---|
| A CRM, an ERP, an internal system: many permissions, states and reports | logic in PostgreSQL |
| Several programs write to the same database | logic in PostgreSQL |
| History and visibility of rows are required | logic in PostgreSQL, or at least policies and triggers under an ORM |
| The product has to run on several database engines | an ORM |
| Complicated calculations with few queries | code of the application |
| An operation that calls other systems, such as payments | the application leads, the database guards the state |
| The team knows C# or Java well, and SQL little | an ORM |

Not everything is in SQL here either. Passwords, the session cookie, limits of requests, drawing a PDF, sending mail and the
process that copies clients are C#.

[ef-filters]: https://github.com/dotnet/EntityFramework.Docs/blob/main/entity-framework/core/querying/filters.md
[ef-bulk]: https://github.com/dotnet/EntityFramework.Docs/blob/main/entity-framework/core/saving/execute-insert-update-delete.md
[ef-extensions]: https://github.com/dotnet/EntityFramework.Docs/blob/main/entity-framework/core/extensions/index.md
[npgsql]: https://www.npgsql.org/efcore/modeling/concurrency.html
[hibernate]: https://docs.hibernate.org/orm/7.0/userguide/html_single/
