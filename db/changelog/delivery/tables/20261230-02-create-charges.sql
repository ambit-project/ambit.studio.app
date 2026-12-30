--liquibase formatted sql

--changeset studio:20261230-02-create-charges splitStatements:false stripComments:false
--comment: What a client has to pay for. Written in the transaction of what caused it, so neither is there without the other.
set local role delivery_owner;

create table delivery.charges (
    id            uuid          primary key default uuidv7(),
    service_id    uuid          not null references delivery.project_services (id),
    name          varchar(200)  not null,
    domain_name   varchar(253),
    net_price     numeric(19,4) not null,
    currency_code varchar(3)    not null,
    period        daterange,
    created_at    timestamptz   not null default now(),
    constraint ck_charges_price check (net_price > 0),
    constraint ck_charges_period check (not isempty(period)),
    -- The procedures check it too, with a better message. This holds also when one of them has a mistake.
    constraint ex_charges_period exclude using gist (service_id extensions.gist_uuid_ops with =, period with &&)
);
comment on table delivery.charges is 'Never changes. The name and the price are from the day of the charge, whatever happens to the service later.';
comment on column delivery.charges.period is 'Without its last day, because the next period begins then. Null for work that is paid for once.';
create unique index ux_charges_one_time on delivery.charges (service_id) where period is null;

-- Without a day nobody would ever be asked to renew it, so nobody would pay. Earlier rows may still be without one.
alter table delivery.project_services
    add constraint ck_project_services_paid_until check (billing = 'one_time' or renews_on is not null or status <> 'active') not valid;

reset role;

--rollback alter table delivery.project_services drop constraint ck_project_services_paid_until;
--rollback drop table delivery.charges;
