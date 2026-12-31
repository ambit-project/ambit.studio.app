--liquibase formatted sql

--changeset studio:20261231-01-create-jobs-app splitStatements:false stripComments:false
--comment: What an administrator sees of the work in the background. Whatever is here becomes a public endpoint of the worker.
create schema jobs_app authorization app_owner;
grant usage on schema jobs_app to app;
alter default privileges for role app_owner in schema jobs_app grant select on tables to app;
alter default privileges for role app_owner in schema jobs_app grant execute on routines to app;

--rollback drop schema jobs_app;
