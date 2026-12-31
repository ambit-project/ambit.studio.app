--liquibase formatted sql

--changeset studio:trigger-auth-personal-keys-log runOnChange:true splitStatements:false stripComments:false
--comment: The history of keys of people. Neither the hash nor the last use gets there.
set local role app_owner;

create or replace trigger personal_keys_log
    after insert or update or delete on auth.personal_keys
    for each row execute function audit.log_change('id', 'key_hash', 'last_used_at', 'created_at');

reset role;
