--liquibase formatted sql

--changeset studio:20261230-01-create-schemas splitStatements:false stripComments:false
--comment: Tables are in auth, audit, crm, delivery and billing. Whatever is in crm_app, delivery_app and billing_app becomes a
--comment: public endpoint. What one service gives another is in the schemas with _internal and _feed.
create schema auth authorization app_owner;
create schema auth_internal authorization app_owner;
create schema audit authorization app_owner;
create schema crm authorization app_owner;
create schema crm_app authorization app_owner;
create schema crm_feed authorization app_owner;
create schema delivery authorization app_owner;
create schema delivery_app authorization app_owner;
create schema delivery_feed authorization app_owner;
create schema delivery_internal authorization app_owner;
create schema billing authorization app_owner;
create schema billing_app authorization app_owner;
create schema billing_internal authorization app_owner;

--rollback drop schema billing_internal;
--rollback drop schema billing_app;
--rollback drop schema billing;
--rollback drop schema delivery_internal;
--rollback drop schema delivery_feed;
--rollback drop schema delivery_app;
--rollback drop schema delivery;
--rollback drop schema crm_feed;
--rollback drop schema crm_app;
--rollback drop schema crm;
--rollback drop schema audit;
--rollback drop schema auth_internal;
--rollback drop schema auth;
