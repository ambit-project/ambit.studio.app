--liquibase formatted sql

--changeset studio:20261230-05-create-sales-actions splitStatements:false stripComments:false
--comment: What people in sales have done. An activity is a plan and an action is a fact, so reports of work count only actions.
set local role app_owner;

create table crm.sales_actions (
    id          uuid        primary key default uuidv7(),
    kind        varchar(20) not null,
    user_id     uuid        not null,
    company_id  uuid        not null references crm.companies (id),
    lead_id     uuid        references crm.leads (id),
    activity_id uuid        references crm.activities (id),
    comment     varchar(1000),
    happened_at timestamptz not null,
    created_at  timestamptz not null default now(),
    constraint ux_sales_actions_activity unique (activity_id),
    constraint ck_sales_actions_kind check (kind in ('call', 'email', 'meeting')),
    constraint ck_sales_actions_comment check (comment = btrim(comment) and comment <> ''),
    constraint ck_sales_actions_time check (happened_at <= created_at)
);
comment on column crm.sales_actions.user_id is 'Who did it, from auth.users.';
comment on column crm.sales_actions.company_id is 'The company of the lead, when there is a lead.';
comment on column crm.sales_actions.activity_id is 'The plan that it carried out. One plan gives at most one action.';
create index ix_sales_actions_user on crm.sales_actions (user_id, happened_at desc);
create index ix_sales_actions_happened on crm.sales_actions (happened_at desc, id);
create index ix_sales_actions_company on crm.sales_actions (company_id, happened_at desc);
create index ix_sales_actions_lead on crm.sales_actions (lead_id);

alter table crm.sales_actions enable row level security;
alter table crm.sales_actions force row level security;
create policy sales_actions_visible on crm.sales_actions
    using (
        user_id = (select auth_internal.actor_id())
        or (select auth_internal.has_permission('leads.all'))
        -- What somebody else has done about my lead.
        or exists (select from crm.leads as l where l.id = lead_id)
    )
    with check (true);

create table crm.recent_companies (
    user_id    uuid        not null,
    company_id uuid        not null references crm.companies (id),
    chosen_at  timestamptz not null default now(),
    constraint pk_recent_companies primary key (user_id, company_id)
);
comment on table crm.recent_companies is 'With which companies a person has worked lately, so they can choose one again without typing.';
create index ix_recent_companies_user on crm.recent_companies (user_id, chosen_at desc);

reset role;

--rollback drop table crm.recent_companies;
--rollback drop table crm.sales_actions;
