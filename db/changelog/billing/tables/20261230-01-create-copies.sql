--liquibase formatted sql

--changeset studio:20261230-01-create-billing-copies splitStatements:false stripComments:false
--comment: Copies of clients from the CRM and of charges from delivery. Invoices will be made from them.
set local role billing_owner;

create table billing.clients (
    id           uuid         primary key,
    name         varchar(200) not null,
    tax_id       varchar(20),
    address      varchar(300),
    country_code varchar(2)   not null,
    email        varchar(254),
    is_active    boolean      not null,
    version      integer      not null
);
comment on table billing.clients is 'A copy. The CRM owns the clients, so nobody changes them here.';
comment on column billing.clients.version is 'An older change that comes late does nothing.';
create index ix_clients_search on billing.clients using gin (name extensions.gin_trgm_ops, tax_id extensions.gin_trgm_ops);

create table billing.charges (
    id            uuid          primary key,
    client_id     uuid          not null references billing.clients (id),
    service_id    uuid          not null,
    project_code  varchar(20)   not null,
    name          varchar(200)  not null,
    domain_name   varchar(253),
    net_price     numeric(19,4) not null,
    currency_code varchar(3)    not null,
    period        daterange,
    charged_at    timestamptz   not null,
    constraint ck_charges_price check (net_price > 0)
);
comment on table billing.charges is 'A copy. Delivery decides what has to be paid for, so nobody changes it here.';
comment on column billing.charges.id is 'The same as in delivery, so the same charge given twice is written once.';
comment on column billing.charges.client_id is 'A charge that comes before its client is refused and stays in delivery until the client is here.';
create index ix_charges_client on billing.charges (client_id, currency_code, charged_at);

reset role;

--rollback drop table billing.charges;
--rollback drop table billing.clients;
