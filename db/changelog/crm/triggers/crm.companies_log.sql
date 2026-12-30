--liquibase formatted sql

--changeset studio:trigger-crm-companies-log runOnChange:true splitStatements:false stripComments:false
--comment: The history of companies.
set local role app_owner;

create or replace trigger companies_log
    after insert or update or delete on crm.companies
    for each row execute function audit.log_change('id', 'client_version', 'created_at', 'created_by');

reset role;
