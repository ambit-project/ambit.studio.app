--liquibase formatted sql

--changeset studio:20261230-04-add-client-consumers splitStatements:false stripComments:false
--comment: Changes of clients for more than one service. Each has its own rows, so none waits for another. Billing also needs what is
--comment: on an invoice, and starts with all the present clients.
set local role app_owner;

alter table crm.client_changes
    add column consumer varchar(20) not null default 'delivery',
    add column tax_id varchar(20),
    add column address varchar(300),
    add column country_code varchar(2),
    add column email varchar(254),
    add constraint ck_client_changes_consumer check (consumer in ('delivery', 'billing')),
    drop constraint ux_client_changes_version,
    add constraint ux_client_changes_version unique (consumer, client_id, version);
alter table crm.client_changes alter column consumer drop default;
comment on table crm.client_changes is
    'What the other services have to know about clients. Written in the transaction that changes the client, taken later by each of them.';
comment on column crm.client_changes.consumer is 'The service that this row is for.';
comment on column crm.companies.client_version is
    'Grows with each change that the copies in delivery and billing need. Zero before the company is a client.';
drop index crm.ix_client_changes_waiting;
create index ix_client_changes_waiting on crm.client_changes (consumer, id) where taken_at is null;

insert into crm.client_changes (consumer, client_id, version, name, is_active, tax_id, address, country_code, email)
select 'billing', c.id, c.client_version, c.name, true, c.tax_id, c.address, c.country_code, c.email
from crm.companies as c
where c.client_since is not null;

reset role;

--rollback delete from crm.client_changes where consumer <> 'delivery';
--rollback drop index crm.ix_client_changes_waiting;
--rollback alter table crm.client_changes drop constraint ux_client_changes_version, drop column consumer, drop column tax_id, drop column address, drop column country_code, drop column email;
--rollback alter table crm.client_changes add constraint ux_client_changes_version unique (client_id, version);
--rollback create index ix_client_changes_waiting on crm.client_changes (id) where taken_at is null;
