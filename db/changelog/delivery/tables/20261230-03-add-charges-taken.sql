--liquibase formatted sql

--changeset studio:20261230-03-add-charges-taken splitStatements:false stripComments:false
--comment: The table of charges is also the queue for billing, so there is no second place that could differ from it.
set local role delivery_owner;

alter table delivery.charges add column taken_at timestamptz;
comment on column delivery.charges.taken_at is 'When billing has copied it. The only column that ever changes.';
create index ix_charges_waiting on delivery.charges (created_at, id) where taken_at is null;

reset role;

--rollback drop index delivery.ix_charges_waiting;
--rollback alter table delivery.charges drop column taken_at;
