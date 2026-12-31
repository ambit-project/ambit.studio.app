--liquibase formatted sql

--changeset studio:trigger-crm-prospects-log runOnChange:true splitStatements:false stripComments:false
--comment: The history of prospects.
set local role app_owner;

create or replace trigger prospects_log
    after insert or update or delete on crm.prospects
    for each row execute function audit.log_change('id', 'created_at', 'created_by');

reset role;
