--liquibase formatted sql

--changeset studio:procedure-auth-internal-own-password-change runOnChange:true splitStatements:false stripComments:false
--comment: The actor changes their own password. Their other sessions end, this one stays.
set local role auth_owner;

create or replace procedure auth_internal.own_password_change(
    p_old_hash text, p_new_hash text, p_token_hash bytea, out p_changed boolean)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.actor_id();
begin
    if v_actor_id is null then
        raise exception 'No actor in this transaction.' using errcode = 'U0001';
    end if;

    update auth.users
    set password_hash = p_new_hash, must_change_password = false
    where id = v_actor_id
      and is_active
      and password_hash = p_old_hash;  -- not changed while the password was being compared
    p_changed := found;

    if p_changed then
        update auth.sessions
        set ended_at = now()
        where user_id = v_actor_id and token_hash <> p_token_hash and ended_at is null;
    end if;
end
$$;

grant execute on procedure auth_internal.own_password_change to studio_gateway;

reset role;
