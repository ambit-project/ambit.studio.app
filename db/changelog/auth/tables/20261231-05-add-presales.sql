--liquibase formatted sql

--changeset studio:20261231-05-add-presales splitStatements:false stripComments:false
--comment: Pre-sales finds companies, sales takes them. Pre-sales does not see companies and leads, so it has no crm.view.
set local role app_owner;

alter table auth.user_roles
    drop constraint ck_user_roles_role,
    add constraint ck_user_roles_role check (
        role in ('admin', 'sales', 'sales_manager', 'delivery', 'accountant', 'marketing', 'presales')
    );

insert into auth.role_permissions (role, permission) values
    ('presales', 'prospects.view'),
    ('presales', 'prospects.add'),
    ('sales', 'prospects.view'),
    ('sales', 'prospects.take'),
    ('sales_manager', 'prospects.view'),
    ('sales_manager', 'prospects.take');

reset role;

--rollback delete from auth.role_permissions where permission like 'prospects.%';
--rollback alter table auth.user_roles drop constraint ck_user_roles_role, add constraint ck_user_roles_role check (role in ('admin', 'sales', 'sales_manager', 'delivery', 'accountant', 'marketing'));
