--liquibase formatted sql

--changeset studio:20261230-01-create-schemas splitStatements:false stripComments:false
--comment: Each area has one owner. Tables are in auth, crm, delivery and audit. Whatever is in crm_app and delivery_app
--comment: becomes a public endpoint. What one service gives another is in auth_internal, crm_feed and delivery_internal.
create schema auth authorization auth_owner;
create schema auth_internal authorization auth_owner;
create schema audit authorization audit_owner;
create schema crm authorization crm_owner;
create schema crm_app authorization crm_owner;
create schema crm_feed authorization crm_owner;
create schema delivery authorization delivery_owner;
create schema delivery_app authorization delivery_owner;
create schema delivery_internal authorization delivery_owner;

--rollback drop schema delivery_internal;
--rollback drop schema delivery_app;
--rollback drop schema delivery;
--rollback drop schema crm_feed;
--rollback drop schema crm_app;
--rollback drop schema crm;
--rollback drop schema audit;
--rollback drop schema auth_internal;
--rollback drop schema auth;
