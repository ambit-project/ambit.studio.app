--liquibase formatted sql

--changeset studio:trigger-delivery-project-services-log runOnChange:true splitStatements:false stripComments:false
--comment: The history of services.
set local role delivery_owner;

create or replace trigger project_services_log
    after insert or update or delete on delivery.project_services
    for each row execute function audit.log_change('id', 'created_at');

reset role;
