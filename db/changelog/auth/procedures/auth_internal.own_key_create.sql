--liquibase formatted sql

--changeset studio:procedure-auth-internal-own-key-create runOnChange:true splitStatements:false stripComments:false
--comment: A key for an agent that works on behalf of whoever asks. Only its hash comes here, because the key itself is shown once
--comment: and kept nowhere.
set local role app_owner;

create or replace procedure auth_internal.own_key_create(
    p_name text, p_days int, p_is_read_only boolean, p_key_hash bytea, p_beginning text, out p_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.actor_id();
    v_name     text := btrim(p_name);
begin
    -- Two requests at once would both see nine keys.
    perform from auth.users as u where u.id = v_actor_id for no key update;
    perform auth_internal.profile_access(v_actor_id);

    if coalesce(v_name, '') = '' or length(v_name) > 100 then
        raise exception 'Give a name of 1 to 100 characters.' using errcode = 'U1015', column = 'name';
    end if;
    if p_days is null or p_days not in (30, 90, 365) then
        raise exception 'A key can be valid for 30, 90 or 365 days.' using errcode = 'U1016', column = 'days';
    end if;
    if (select count(*) from auth.personal_keys as k where k.user_id = v_actor_id and auth.is_open_key(k)) >= 10 then
        raise exception 'You already have 10 keys. Revoke one that is not needed.' using errcode = 'U1916';
    end if;

    insert into auth.personal_keys (user_id, name, key_hash, beginning, is_read_only, valid_until)
    values (v_actor_id, v_name, p_key_hash, p_beginning, p_is_read_only, now() + make_interval(days => p_days))
    returning id into p_id;
end
$$;

grant execute on procedure auth_internal.own_key_create to app;

reset role;
