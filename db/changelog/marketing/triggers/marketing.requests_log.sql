--liquibase formatted sql

--changeset studio:trigger-marketing-requests-log runOnChange:true splitStatements:false stripComments:false
--comment: The history of requests.
set local role app_owner;

create or replace trigger requests_log
    after insert or update or delete on marketing.requests
    for each row execute function audit.log_change('id', 'created_at');

reset role;
