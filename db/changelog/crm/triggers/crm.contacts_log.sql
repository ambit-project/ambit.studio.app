--liquibase formatted sql

--changeset studio:trigger-crm-contacts-log runOnChange:true splitStatements:false stripComments:false
--comment: The history of contacts.
set local role app_owner;

create or replace trigger contacts_log
    after insert or update or delete on crm.contacts
    for each row execute function audit.log_change('id', 'created_at');

reset role;
