--liquibase formatted sql

--changeset studio:20261230-05-create-billing-schemas splitStatements:false stripComments:false
--comment: The third service. It takes clients from crm_feed and what they have to pay for from delivery_feed.
create schema billing authorization billing_owner;
create schema billing_app authorization billing_owner;
create schema billing_internal authorization billing_owner;
create schema delivery_feed authorization delivery_owner;

grant usage on schema auth_internal to billing_owner, studio_billing;
grant usage on schema extensions to billing_owner;
grant usage on schema crm_feed, delivery_feed, billing_app, billing_internal to studio_billing;

alter default privileges for role billing_owner revoke execute on routines from public;
alter default privileges for role billing_owner in schema billing_app grant select on tables to studio_billing;
alter default privileges for role billing_owner in schema billing_app grant execute on routines to studio_billing;

--rollback alter default privileges for role billing_owner in schema billing_app revoke execute on routines from studio_billing;
--rollback alter default privileges for role billing_owner in schema billing_app revoke select on tables from studio_billing;
--rollback alter default privileges for role billing_owner grant execute on routines to public;
--rollback revoke usage on schema crm_feed from studio_billing;
--rollback revoke usage on schema extensions from billing_owner;
--rollback revoke usage on schema auth_internal from billing_owner, studio_billing;
--rollback drop schema delivery_feed;
--rollback drop schema billing_internal;
--rollback drop schema billing_app;
--rollback drop schema billing;
