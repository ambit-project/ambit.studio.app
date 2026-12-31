--liquibase formatted sql

--changeset studio:20261231-05-create-prospects splitStatements:false stripComments:false
--comment: A company that somebody has found, before sales decides whether to talk to it. Not a company of the CRM yet.
set local role app_owner;

alter table crm.companies
    add column website varchar(500);
comment on column crm.companies.website is 'Safe to click: only http or https. The server never opens it.';

create table crm.prospects (
    id              uuid         primary key default uuidv7(),
    name            varchar(200) not null,
    tax_id          varchar(10),
    website         varchar(500),
    temperature     varchar(10)  not null,
    note            varchar(1000),
    status          varchar(20)  not null default 'new',
    taker_id        uuid,
    company_id      uuid         references crm.companies (id),
    rejected_reason varchar(500),
    created_at      timestamptz  not null default now(),
    created_by      uuid         not null,
    constraint ck_prospects_name check (name = btrim(name) and name <> ''),
    constraint ck_prospects_tax_id check (tax_id ~ '^[0-9]{10}$'),
    constraint ck_prospects_temperature check (temperature in ('hot', 'cold')),
    constraint ck_prospects_status check (status in ('new', 'taken', 'converted', 'rejected')),
    constraint ck_prospects_taker check (
        case status when 'new' then taker_id is null when 'rejected' then true else taker_id is not null end
    ),
    constraint ck_prospects_company check ((status = 'converted') = (company_id is not null)),
    constraint ck_prospects_rejected check ((status = 'rejected') = (rejected_reason is not null))
);
comment on table crm.prospects is 'Not crm.contacts, which are people in a company.';
comment on column crm.prospects.tax_id is 'Polish NIP, only digits.';
comment on column crm.prospects.taker_id is
    'Who in sales has taken it, from auth.users, without a foreign key, because it is another area. Null when it is free.';
comment on column crm.prospects.company_id is 'What it has become: a new company, or one that was already there.';

-- A rejected one may be found again.
create unique index ux_prospects_tax_id on crm.prospects (tax_id) where tax_id is not null and status in ('new', 'taken');
create index ix_prospects_status on crm.prospects (status, id);
create index ix_prospects_taker on crm.prospects (taker_id, id);
create index ix_prospects_company on crm.prospects (company_id);
create index ix_prospects_search on crm.prospects
    using gin (name extensions.gin_trgm_ops, tax_id extensions.gin_trgm_ops);

reset role;

--rollback drop table crm.prospects;
--rollback alter table crm.companies drop column website;
