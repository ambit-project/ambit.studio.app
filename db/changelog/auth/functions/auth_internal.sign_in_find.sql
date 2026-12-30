--liquibase formatted sql

--changeset studio:function-auth-internal-sign-in-find runOnChange:true splitStatements:false stripComments:false
--comment: The hash to compare the password with. No row for an unknown or blocked person and during a pause.
set local role auth_owner;

create or replace function auth_internal.sign_in_find(p_login text)
    returns table (user_id uuid, password_hash text)
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    select u.id, u.password_hash
    from auth.users as u
    where lower(u.login) = lower(p_login)
      and u.is_active
      and not auth_internal.login_is_paused(p_login)
$$;

grant execute on function auth_internal.sign_in_find to studio_gateway;

reset role;
