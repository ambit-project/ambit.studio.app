--liquibase formatted sql

--changeset studio:20261230-05-create-crm-internal splitStatements:false stripComments:false
--comment: What the CRM gives to its own code that works with files, and to the worker. It is not a part of the API.
create schema crm_internal authorization app_owner;
grant usage on schema crm_internal to app;

--rollback drop schema crm_internal;
