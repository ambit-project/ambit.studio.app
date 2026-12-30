--liquibase formatted sql

--changeset studio:trigger-crm-sales-actions-log runOnChange:true splitStatements:false stripComments:false
--comment: The history of actions: who added and who deleted them.
set local role app_owner;

create or replace trigger sales_actions_log
    after insert or update or delete on crm.sales_actions
    for each row execute function audit.log_change('id', 'created_at');

reset role;
