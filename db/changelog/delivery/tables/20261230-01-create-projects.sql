--liquibase formatted sql

--changeset studio:20261230-01-create-projects splitStatements:false stripComments:false
--comment: Clients copied from the CRM, projects for them and what is delivered in a project.
set local role delivery_owner;

create table delivery.clients (
    id        uuid         primary key,
    name      varchar(200) not null,
    is_active boolean      not null,
    version   integer      not null
);
comment on table delivery.clients is 'A copy. The CRM owns the clients, so nobody changes them here.';
comment on column delivery.clients.id is 'The same as in the CRM, without a foreign key, because the services do not share tables.';
comment on column delivery.clients.version is 'An older change that comes late does nothing.';
create index ix_clients_name_search on delivery.clients using gin (name extensions.gin_trgm_ops);

create table delivery.project_numbers (
    year        integer primary key,
    last_number integer not null
);

create table delivery.projects (
    id         uuid         primary key default uuidv7(),
    code       varchar(20)  not null constraint ux_projects_code unique,
    name       varchar(200) not null,
    client_id  uuid         not null references delivery.clients (id),
    manager_id uuid         not null,
    status     varchar(20)  not null default 'planned',
    starts_on  date,
    ends_on    date,
    created_at timestamptz  not null default now(),
    constraint ck_projects_name check (name = btrim(name) and name <> ''),
    constraint ck_projects_status check (status in ('planned', 'active', 'on_hold', 'done', 'cancelled')),
    constraint ck_projects_days check (ends_on >= starts_on)
);
comment on column delivery.projects.code is 'For people, e.g. P-2027-001. The year is the one in Poland.';
comment on column delivery.projects.manager_id is 'The person who leads it, from auth.users.';
create index ix_projects_client on delivery.projects (client_id);
create index ix_projects_manager_open on delivery.projects (manager_id, ends_on) where status in ('planned', 'active', 'on_hold');
create index ix_projects_created on delivery.projects (created_at desc, id);

create table delivery.project_status_history (
    id          bigint      generated always as identity primary key,
    project_id  uuid        not null references delivery.projects (id),
    from_status varchar(20),
    to_status   varchar(20) not null,
    actor_id    uuid        not null,
    changed_at  timestamptz not null default now()
);
comment on column delivery.project_status_history.from_status is 'Null when the project was created.';
create index ix_project_status_history_project on delivery.project_status_history (project_id, id);

create table delivery.project_services (
    id            uuid          primary key default uuidv7(),
    project_id    uuid          not null references delivery.projects (id),
    kind          varchar(20)   not null,
    name          varchar(200)  not null,
    net_price     numeric(19,4) not null,
    currency_code varchar(3)    not null,
    billing       varchar(20)   not null,
    domain_name   varchar(253),
    renews_on     date,
    status        varchar(20)   not null default 'active',
    created_at    timestamptz   not null default now(),
    constraint ck_project_services_name check (name = btrim(name) and name <> ''),
    constraint ck_project_services_kind check (kind in ('software', 'it_service', 'cloud', 'domain')),
    constraint ck_project_services_price check (net_price >= 0),
    constraint ck_project_services_currency check (currency_code in ('PLN', 'EUR', 'USD')),
    constraint ck_project_services_billing check (billing in ('one_time', 'monthly', 'yearly')),
    constraint ck_project_services_domain_name check ((kind = 'domain') = (domain_name is not null)),
    constraint ck_project_services_domain_renewal check (kind <> 'domain' or renews_on is not null),
    constraint ck_project_services_renewal check (renews_on is null or billing <> 'one_time'),
    constraint ck_project_services_status check (status in ('active', 'finished', 'cancelled'))
);
comment on column delivery.project_services.net_price is 'For the whole work, for a month or for a year, as billing says.';
comment on column delivery.project_services.renews_on is 'Until this day it is paid for.';
create index ix_project_services_project on delivery.project_services (project_id, created_at);
create index ix_project_services_renewal on delivery.project_services (renews_on, id) where status = 'active';

reset role;

--rollback drop table delivery.project_services;
--rollback drop table delivery.project_status_history;
--rollback drop table delivery.projects;
--rollback drop table delivery.project_numbers;
--rollback drop table delivery.clients;
