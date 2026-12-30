--liquibase formatted sql

--changeset studio:20270101-01-create-schemas splitStatements:false stripComments:false
--comment: Tables are in auth, audit and shop. Whatever is in shop_app becomes a public endpoint.
create schema auth authorization app_owner;
create schema auth_internal authorization app_owner;
create schema audit authorization app_owner;
create schema shop authorization app_owner;
create schema shop_app authorization app_owner;
grant usage on schema auth_internal, shop_app to app;

-- A new routine is closed to everyone, except in shop_app. There "tables" are only views.
alter default privileges for role app_migrator, app_owner revoke execute on routines from public;
alter default privileges for role app_owner in schema shop_app grant select on tables to app;
alter default privileges for role app_owner in schema shop_app grant execute on routines to app;

--rollback alter default privileges for role app_owner in schema shop_app revoke execute on routines from app;
--rollback alter default privileges for role app_owner in schema shop_app revoke select on tables from app;
--rollback alter default privileges for role app_migrator, app_owner grant execute on routines to public;
--rollback drop schema shop_app;
--rollback drop schema shop;
--rollback drop schema audit;
--rollback drop schema auth_internal;
--rollback drop schema auth;
