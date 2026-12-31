--liquibase formatted sql

--changeset studio:trigger-auth-api-keys-log runOnChange:true splitStatements:false stripComments:false
--comment: The history of keys. Neither the hash nor the last use gets there, and who did it is in every entry anyway.
set local role app_owner;

create or replace trigger api_keys_log
    after insert or update or delete on auth.api_keys
    for each row execute function audit.log_change(
        'id', 'key_hash', 'last_used_at', 'created_by', 'created_at', 'revoked_by');

reset role;
