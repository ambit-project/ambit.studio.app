--liquibase formatted sql

--changeset studio:trigger-auth-user-roles-log runOnChange:true splitStatements:false stripComments:false
--comment: The history of roles, under the id of the person.
set local role auth_owner;

create or replace trigger user_roles_log
    after insert or update or delete on auth.user_roles
    for each row execute function audit.log_change('user_id');

reset role;
