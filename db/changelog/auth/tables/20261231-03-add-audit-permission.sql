--liquibase formatted sql

--changeset studio:20261231-03-add-audit-permission splitStatements:false stripComments:false
--comment: Who may look into the history of everything, with values from every area.
set local role app_owner;

insert into auth.role_permissions (role, permission) values
    ('admin', 'audit.view');

reset role;

--rollback delete from auth.role_permissions where permission = 'audit.view';
