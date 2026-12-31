--liquibase formatted sql

--changeset studio:trigger-marketing-request-links-log runOnChange:true splitStatements:false stripComments:false
--comment: The history of links of requests.
set local role app_owner;

create or replace trigger request_links_log
    after insert or update or delete on marketing.request_links
    for each row execute function audit.log_change('id', 'added_after_done', 'added_by', 'created_at');

reset role;
