--liquibase formatted sql

--changeset studio:20261231-03-create-audit-app splitStatements:false stripComments:false
--comment: The history of everything, only to read. Whatever is in audit_app becomes a public endpoint of the gateway.
create schema audit_app authorization app_owner;
grant usage on schema audit_app to app;
alter default privileges for role app_owner in schema audit_app grant select on tables to app;
alter default privileges for role app_owner in schema audit_app grant execute on routines to app;

--rollback drop schema audit_app;
