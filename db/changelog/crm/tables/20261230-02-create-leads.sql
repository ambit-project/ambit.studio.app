--liquibase formatted sql

--changeset studio:20261230-02-create-leads splitStatements:false stripComments:false
--comment: Leads, their stages and activities. A person sees their own, and with leads.all also those of others.
set local role crm_owner;

create table crm.leads (
    id              uuid          primary key default uuidv7(),
    company_id      uuid          not null references crm.companies (id),
    title           varchar(200)  not null,
    owner_id        uuid          not null,
    stage           varchar(20)   not null default 'new',
    estimated_value numeric(19,4) not null,
    currency_code   varchar(3)    not null,
    lost_reason     varchar(500),
    closed_at       timestamptz,
    created_at      timestamptz   not null default now(),
    constraint ck_leads_title check (title = btrim(title) and title <> ''),
    constraint ck_leads_stage check (stage in ('new', 'contacted', 'offer', 'won', 'lost')),
    constraint ck_leads_value check (estimated_value >= 0),
    constraint ck_leads_currency check (currency_code in ('PLN', 'EUR', 'USD')),
    constraint ck_leads_closed check ((stage in ('won', 'lost')) = (closed_at is not null)),
    constraint ck_leads_lost_reason check ((stage = 'lost') = (lost_reason is not null))
);
comment on column crm.leads.owner_id is 'The person who works on it, from auth.users.';
comment on column crm.leads.estimated_value is 'Net. After winning it is the value of the sale.';
create index ix_leads_company on crm.leads (company_id);
create index ix_leads_owner_open on crm.leads (owner_id, stage) where closed_at is null;
create index ix_leads_created on crm.leads (created_at desc, id);
create index ix_leads_won on crm.leads (closed_at) include (owner_id, estimated_value, currency_code) where stage = 'won';

create table crm.lead_stage_history (
    id         bigint      generated always as identity primary key,
    lead_id    uuid        not null references crm.leads (id),
    from_stage varchar(20),
    to_stage   varchar(20) not null,
    actor_id   uuid        not null,
    changed_at timestamptz not null default now()
);
comment on column crm.lead_stage_history.from_stage is 'Null when the lead was created.';
create index ix_lead_stage_history_lead on crm.lead_stage_history (lead_id, id);

create table crm.activities (
    id          uuid         primary key default uuidv7(),
    kind        varchar(20)  not null,
    title       varchar(200) not null,
    assignee_id uuid         not null,
    company_id  uuid         references crm.companies (id),
    lead_id     uuid         references crm.leads (id),
    starts_at   timestamptz  not null,
    ends_at     timestamptz,
    done_at     timestamptz,
    created_at  timestamptz  not null default now(),
    constraint ck_activities_title check (title = btrim(title) and title <> ''),
    constraint ck_activities_kind check (kind in ('task', 'call', 'meeting', 'follow_up')),
    constraint ck_activities_time check (ends_at >= starts_at),
    constraint ck_activities_company check (lead_id is null or company_id is not null)
);
comment on column crm.activities.company_id is 'The company of the lead, when there is a lead.';
create index ix_activities_assignee on crm.activities (assignee_id, starts_at);
create index ix_activities_starts on crm.activities (starts_at);
create index ix_activities_company on crm.activities (company_id, starts_at);
create index ix_activities_next_step on crm.activities (lead_id, starts_at) where done_at is null;

-- Views and procedures run as the owner, so the policies have to apply to the owner too. A function in brackets with select
-- is called once for a query, not once for a row.
alter table crm.leads enable row level security;
alter table crm.leads force row level security;
create policy leads_visible on crm.leads
    using (owner_id = (select auth_internal.actor_id()) or (select auth_internal.has_permission('leads.all')))
    with check (true);

alter table crm.lead_stage_history enable row level security;
alter table crm.lead_stage_history force row level security;
create policy lead_stage_history_visible on crm.lead_stage_history
    using (exists (select from crm.leads as l where l.id = lead_id))
    with check (true);

alter table crm.activities enable row level security;
alter table crm.activities force row level security;
create policy activities_visible on crm.activities
    using (
        assignee_id = (select auth_internal.actor_id())
        or (select auth_internal.has_permission('leads.all'))
        -- What somebody else plans for my lead.
        or exists (select from crm.leads as l where l.id = lead_id)
    )
    with check (true);

reset role;

--rollback drop table crm.activities;
--rollback drop table crm.lead_stage_history;
--rollback drop table crm.leads;
