--liquibase formatted sql

--changeset studio:function-auth-internal-session-find runOnChange:true splitStatements:false stripComments:false
--comment: Who asks and what they may do now: a person by a session, or an agent by a key of that person. No row when neither is
--comment: valid. Changes nothing.
set local role app_owner;

-- The earlier one had fewer columns, and those cannot be changed in place.
drop function if exists auth_internal.session_find(bytea);

create function auth_internal.session_find(p_token_hash bytea)
    returns table (
        user_id uuid, login text, name text, must_change_password boolean, permissions text[], is_agent boolean,
        is_read_only boolean)
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    select u.id, u.login::text, u.name::text, u.must_change_password,
           array(
               select distinct rp.permission::text
               from auth.user_roles as ur
               join auth.role_permissions as rp on rp.role = ur.role
               where ur.user_id = u.id and not u.must_change_password
               order by 1
           ),
           f.is_agent, f.is_read_only
    from (
        select s.user_id, false as is_agent, false as is_read_only
        from auth.sessions as s
        where s.token_hash = p_token_hash and auth_internal.is_open_session(s)
        union all
        select k.user_id, true, k.is_read_only
        from auth.personal_keys as k
        where k.key_hash = p_token_hash and auth.is_open_key(k)
    ) as f
    join auth.users as u on u.id = f.user_id
    where u.is_active
$$;

grant execute on function auth_internal.session_find to app;

reset role;
