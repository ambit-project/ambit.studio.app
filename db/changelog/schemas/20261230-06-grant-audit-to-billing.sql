--liquibase formatted sql

--changeset studio:20261230-06-grant-audit-to-billing splitStatements:false stripComments:false
--comment: Invoices, payments and terms have a history of changes.
grant usage on schema audit to billing_owner;

--rollback revoke usage on schema audit from billing_owner;
