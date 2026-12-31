--liquibase formatted sql

--changeset studio:20261231-05-create-presales-app splitStatements:false stripComments:false
--comment: A second door to the CRM, for people who find companies but do not sell. Whatever is here becomes a public endpoint of the
--comment: CRM service. The tables stay in crm.
create schema presales_app authorization app_owner;
grant usage on schema presales_app to app;
alter default privileges for role app_owner in schema presales_app grant select on tables to app;
alter default privileges for role app_owner in schema presales_app grant execute on routines to app;

--rollback drop schema presales_app;
