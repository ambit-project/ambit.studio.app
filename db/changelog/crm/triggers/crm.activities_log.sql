--liquibase formatted sql

--changeset studio:trigger-crm-activities-log runOnChange:true splitStatements:false stripComments:false
--comment: The history of activities.
set local role app_owner;

create or replace trigger activities_log
    after insert or update or delete on crm.activities
    for each row execute function audit.log_change('id', 'created_at');

reset role;
