--liquibase formatted sql

--changeset studio:trigger-crm-leads-log runOnChange:true splitStatements:false stripComments:false
--comment: The history of leads.
set local role app_owner;

create or replace trigger leads_log
    after insert or update or delete on crm.leads
    for each row execute function audit.log_change('id', 'created_at');

reset role;
