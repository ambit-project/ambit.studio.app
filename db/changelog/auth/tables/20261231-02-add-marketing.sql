--liquibase formatted sql

--changeset studio:20261231-02-add-marketing splitStatements:false stripComments:false
--comment: Sales orders campaigns and posts, marketing makes them.
set local role app_owner;

alter table auth.user_roles
    drop constraint ck_user_roles_role,
    add constraint ck_user_roles_role check (role in ('admin', 'sales', 'sales_manager', 'delivery', 'accountant', 'marketing'));

insert into auth.role_permissions (role, permission) values
    ('sales', 'marketing.view'),
    ('sales', 'marketing.order'),
    ('sales_manager', 'marketing.view'),
    ('sales_manager', 'marketing.order'),
    ('sales_manager', 'marketing.accept_all'),
    ('marketing', 'marketing.view'),
    ('marketing', 'marketing.work');

reset role;

--rollback delete from auth.role_permissions where permission like 'marketing.%';
--rollback alter table auth.user_roles drop constraint ck_user_roles_role, add constraint ck_user_roles_role check (role in ('admin', 'sales', 'sales_manager', 'delivery', 'accountant'));
