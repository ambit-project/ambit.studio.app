--liquibase formatted sql

--changeset studio:trigger-auth-users-log runOnChange:true splitStatements:false stripComments:false
--comment: The history of accounts. The hash of a password must never get there.
set local role auth_owner;

create or replace trigger users_log
    after insert or update or delete on auth.users
    for each row execute function audit.log_change('id', 'password_hash', 'created_at');

reset role;
