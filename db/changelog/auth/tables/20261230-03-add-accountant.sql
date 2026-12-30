--liquibase formatted sql

--changeset studio:20261230-03-add-accountant splitStatements:false stripComments:false
--comment: Who works with invoices, and who only sees them.
set local role auth_owner;

alter table auth.user_roles
    drop constraint ck_user_roles_role,
    add constraint ck_user_roles_role check (role in ('admin', 'sales', 'sales_manager', 'delivery', 'accountant'));

insert into auth.role_permissions (role, permission) values
    ('accountant', 'billing.view'),
    ('accountant', 'billing.manage'),
    ('sales_manager', 'billing.view');

reset role;

--rollback delete from auth.role_permissions where permission like 'billing.%';
--rollback alter table auth.user_roles drop constraint ck_user_roles_role, add constraint ck_user_roles_role check (role in ('admin', 'sales', 'sales_manager', 'delivery'));
