--liquibase formatted sql

--changeset studio:20261230-03-grant-schemas splitStatements:false stripComments:false
--comment: No service may use a table. A new routine is closed to everyone, except in the three public schemas, where it is
--comment: open to the service that turns it into an endpoint.
grant usage on schema auth_internal, crm_app, crm_feed, delivery_app, delivery_feed, delivery_internal, billing_app,
    billing_internal to app;

alter default privileges for role app_migrator, app_owner revoke execute on routines from public;

-- In these schemas "tables" are only views.
alter default privileges for role app_owner in schema crm_app, delivery_app, billing_app grant select on tables to app;
alter default privileges for role app_owner in schema crm_app, delivery_app, billing_app grant execute on routines to app;

--rollback alter default privileges for role app_owner in schema crm_app, delivery_app, billing_app revoke execute on routines from app;
--rollback alter default privileges for role app_owner in schema crm_app, delivery_app, billing_app revoke select on tables from app;
--rollback alter default privileges for role app_migrator, app_owner grant execute on routines to public;
--rollback revoke usage on schema auth_internal, crm_app, crm_feed, delivery_app, delivery_feed, delivery_internal, billing_app, billing_internal from app;
