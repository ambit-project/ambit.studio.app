--liquibase formatted sql

--changeset studio:20261230-03-grant-schemas splitStatements:false stripComments:false
--comment: No service may use a table. A new routine is closed to everyone, except in the two public schemas, where it is
--comment: open to the service that turns it into an endpoint.
grant usage on schema auth_internal
    to audit_owner, crm_owner, delivery_owner, studio_gateway, studio_crm, studio_delivery;
grant usage on schema audit to auth_owner, crm_owner, delivery_owner;
grant usage on schema crm_app to studio_crm;
grant usage on schema crm_feed to studio_delivery;
grant usage on schema delivery_app, delivery_internal to studio_delivery;

alter default privileges for role studio_migrator, auth_owner, audit_owner, crm_owner, delivery_owner
    revoke execute on routines from public;

-- In these schemas "tables" are only views.
alter default privileges for role crm_owner in schema crm_app grant select on tables to studio_crm;
alter default privileges for role crm_owner in schema crm_app grant execute on routines to studio_crm;
alter default privileges for role delivery_owner in schema delivery_app grant select on tables to studio_delivery;
alter default privileges for role delivery_owner in schema delivery_app grant execute on routines to studio_delivery;

--rollback alter default privileges for role delivery_owner in schema delivery_app revoke execute on routines from studio_delivery;
--rollback alter default privileges for role delivery_owner in schema delivery_app revoke select on tables from studio_delivery;
--rollback alter default privileges for role crm_owner in schema crm_app revoke execute on routines from studio_crm;
--rollback alter default privileges for role crm_owner in schema crm_app revoke select on tables from studio_crm;
--rollback alter default privileges for role studio_migrator, auth_owner, audit_owner, crm_owner, delivery_owner grant execute on routines to public;
--rollback revoke usage on schema delivery_app, delivery_internal from studio_delivery;
--rollback revoke usage on schema crm_feed from studio_delivery;
--rollback revoke usage on schema crm_app from studio_crm;
--rollback revoke usage on schema audit from auth_owner, crm_owner, delivery_owner;
--rollback revoke usage on schema auth_internal from audit_owner, crm_owner, delivery_owner, studio_gateway, studio_crm, studio_delivery;
