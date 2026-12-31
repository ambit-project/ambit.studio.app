--liquibase formatted sql

--changeset studio:20261231-02-add-mail-withdrawal splitStatements:false stripComments:false
--comment: A mail that has not gone does not go after its lead was closed.
set local role app_owner;

alter table crm.offer_mails
    add column withdrawn_at timestamptz;
comment on column crm.offer_mails.withdrawn_at is
    'When the lead was closed. Written here, because the worker does not see leads. Opening the lead again does not bring the mail back.';

reset role;

--rollback alter table crm.offer_mails drop column withdrawn_at;
