--liquibase formatted sql

--changeset studio:procedure-auth-internal-api-key-create runOnChange:true splitStatements:false stripComments:false
--comment: A key for a program. Only its hash comes here, because the key itself is shown once and kept nowhere.
set local role app_owner;

create or replace procedure auth_internal.api_key_create(
    p_name text, p_days int, p_key_hash bytea, p_beginning text, out p_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid;
    v_name     text := btrim(p_name);
begin
    -- Two people at once would both see nine keys. The permission is checked after waiting, because it may be gone.
    perform pg_advisory_xact_lock(hashtext('studio.api_keys'));
    v_actor_id := auth_internal.require_permission('api_keys.manage');

    if coalesce(v_name, '') = '' or length(v_name) > 100 then
        raise exception 'Give a name of 1 to 100 characters.' using errcode = 'U1015', column = 'name';
    end if;
    if p_days is null or p_days not in (30, 90, 365) then
        raise exception 'A key can be valid for 30, 90 or 365 days.' using errcode = 'U1016', column = 'days';
    end if;
    -- Also those of a blocked person, because they work again when the person is let in.
    if (select count(*) from auth.api_keys as k where k.revoked_at is null and k.valid_until > now()) >= 10 then
        raise exception 'There are already 10 keys in use. Revoke one that is not needed.' using errcode = 'U1916';
    end if;

    insert into auth.api_keys (name, key_hash, beginning, created_by, valid_until)
    values (v_name, p_key_hash, p_beginning, v_actor_id, now() + make_interval(days => p_days))
    returning id into p_id;
end
$$;

grant execute on procedure auth_internal.api_key_create to app;

reset role;
