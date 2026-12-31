--liquibase formatted sql

--changeset studio:function-auth-is-open-key runOnChange:true splitStatements:false stripComments:false
--comment: Whether a key of a person still works. The only place that says it.
set local role app_owner;

create or replace function auth.is_open_key(p_key auth.personal_keys) returns boolean
    language sql
    stable
    set search_path = pg_catalog, pg_temp
as $$
    select p_key.revoked_at is null and p_key.valid_until > now()
$$;

reset role;
