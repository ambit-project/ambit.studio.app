--liquibase formatted sql

--changeset studio:20261231-01-add-jobs-permissions splitStatements:false stripComments:false
--comment: Who looks after the work in the background.
set local role app_owner;

insert into auth.role_permissions (role, permission) values
    ('admin', 'jobs.view'),
    ('admin', 'jobs.manage');

reset role;

--rollback delete from auth.role_permissions where permission like 'jobs.%';
