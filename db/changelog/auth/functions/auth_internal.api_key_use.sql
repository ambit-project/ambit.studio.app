--liquibase formatted sql

--changeset studio:function-auth-internal-api-key-use runOnChange:true splitStatements:false stripComments:false
--comment: Finds a key that may do this, and remembers when it was used. Never says why there is none.
set local role app_owner;

create or replace function auth_internal.api_key_use(p_key_hash bytea, p_permission text)
    returns table (id uuid, name text)
    language sql
    volatile
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    -- One statement, so a key revoked at the same moment does not get through.
    update auth.api_keys as k
    set last_used_at = now()
    where k.key_hash = p_key_hash
      and k.permission = p_permission
      and k.revoked_at is null
      and k.valid_until > now()
      and auth.api_key_creator_allowed(k.created_by)
    returning k.id, k.name::text
$$;

grant execute on function auth_internal.api_key_use to app;

reset role;
