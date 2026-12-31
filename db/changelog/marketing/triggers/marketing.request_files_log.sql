--liquibase formatted sql

--changeset studio:trigger-marketing-request-files-log runOnChange:true splitStatements:false stripComments:false
--comment: The history of files of requests. The key of the storage stays out of it.
set local role app_owner;

create or replace trigger request_files_log
    after insert or update or delete on marketing.request_files
    for each row execute function audit.log_change('id', 'file_key', 'added_by', 'created_at');

reset role;
