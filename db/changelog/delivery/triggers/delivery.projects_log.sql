--liquibase formatted sql

--changeset studio:trigger-delivery-projects-log runOnChange:true splitStatements:false stripComments:false
--comment: The history of projects.
set local role delivery_owner;

create or replace trigger projects_log
    after insert or update or delete on delivery.projects
    for each row execute function audit.log_change('id', 'created_at');

reset role;
