--liquibase formatted sql

--changeset studio:20261230-02-grant-change-log splitStatements:false stripComments:false
--comment: The owners show the history of their own rows in views. Each view joins its table, so row-level security hides the rest.
set local role audit_owner;

grant select on audit.change_log to crm_owner, delivery_owner;

reset role;

--rollback revoke select on audit.change_log from crm_owner, delivery_owner;
