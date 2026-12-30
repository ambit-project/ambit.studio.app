--liquibase formatted sql

--changeset studio:20261230-01-create-companies splitStatements:false stripComments:false
--comment: Companies, people in them and notes. Everybody in sales sees all of them.
set local role crm_owner;

create table crm.companies (
    id             uuid         primary key default uuidv7(),
    name           varchar(200) not null,
    tax_id         varchar(10),
    phone          varchar(50),
    email          varchar(254),
    address        varchar(300),
    client_since   timestamptz,
    client_version integer      not null default 0,
    created_at     timestamptz  not null default now(),
    created_by     uuid         not null,
    constraint ck_companies_name check (name = btrim(name) and name <> ''),
    constraint ck_companies_tax_id check (tax_id ~ '^[0-9]{10}$'),
    constraint ck_companies_client check ((client_since is null) = (client_version = 0))
);
comment on column crm.companies.tax_id is 'Polish NIP, only digits.';
comment on column crm.companies.client_since is 'When the first lead was won. Null for a company that has bought nothing yet.';
comment on column crm.companies.client_version is 'Grows with each change that the copy in delivery needs. Zero before the company is a client.';
create unique index ux_companies_tax_id on crm.companies (tax_id) where tax_id is not null;
create index ix_companies_name on crm.companies (name, id);
create index ix_companies_clients on crm.companies (client_since, id) where client_since is not null;
create index ix_companies_search on crm.companies
    using gin (name extensions.gin_trgm_ops, tax_id extensions.gin_trgm_ops);
comment on index crm.ix_companies_search is
    'For ILIKE ''%phrase%''. It works because this table has no row-level security: with it, PostgreSQL may not run ILIKE before the policy.';

create table crm.contacts (
    id         uuid         primary key default uuidv7(),
    company_id uuid         not null references crm.companies (id),
    name       varchar(200) not null,
    position   varchar(100),
    phone      varchar(50),
    email      varchar(254),
    created_at timestamptz  not null default now(),
    constraint ck_contacts_name check (name = btrim(name) and name <> '')
);
create index ix_contacts_company on crm.contacts (company_id, name);

create table crm.notes (
    id         uuid          primary key default uuidv7(),
    company_id uuid          not null references crm.companies (id),
    body       varchar(4000) not null,
    author_id  uuid          not null,
    created_at timestamptz   not null default now()
);
create index ix_notes_company on crm.notes (company_id, created_at desc);

create table crm.client_changes (
    id         bigint       generated always as identity primary key,
    client_id  uuid         not null references crm.companies (id),
    version    integer      not null,
    name       varchar(200) not null,
    is_active  boolean      not null,
    created_at timestamptz  not null default now(),
    taken_at   timestamptz,
    constraint ux_client_changes_version unique (client_id, version)
);
comment on table crm.client_changes is
    'What delivery has to know about clients. Written in the transaction that changes the client, taken later by delivery.';
create index ix_client_changes_waiting on crm.client_changes (id) where taken_at is null;

reset role;

--rollback drop table crm.client_changes;
--rollback drop table crm.notes;
--rollback drop table crm.contacts;
--rollback drop table crm.companies;
