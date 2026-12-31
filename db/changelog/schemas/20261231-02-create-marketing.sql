--liquibase formatted sql

--changeset studio:20261231-02-create-marketing splitStatements:false stripComments:false
--comment: Requests for marketing. Whatever is in marketing_app becomes a public endpoint of the gateway.
create schema marketing authorization app_owner;
create schema marketing_app authorization app_owner;
grant usage on schema marketing_app to app;
alter default privileges for role app_owner in schema marketing_app grant select on tables to app;
alter default privileges for role app_owner in schema marketing_app grant execute on routines to app;

--rollback drop schema marketing_app;
--rollback drop schema marketing;
