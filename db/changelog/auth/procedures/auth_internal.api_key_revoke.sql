--liquibase formatted sql

--changeset studio:procedure-auth-internal-api-key-revoke runOnChange:true splitStatements:false stripComments:false
--comment: Ends a key for good. The row stays, so it is known who had which key.
set local role app_owner;

create or replace procedure auth_internal.api_key_revoke(p_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('api_keys.manage');
    v_key      auth.api_keys;
begin
    select * into v_key from auth.api_keys where id = p_id for update;
    if not found then
        raise exception 'This key does not exist.' using errcode = 'U1408';
    end if;
    if v_key.revoked_at is not null then
        raise exception 'This key is already revoked.' using errcode = 'U1917';
    end if;

    update auth.api_keys set revoked_at = now(), revoked_by = v_actor_id where id = p_id;
end
$$;

grant execute on procedure auth_internal.api_key_revoke to app;

reset role;
