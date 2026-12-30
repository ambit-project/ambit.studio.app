--liquibase formatted sql

--changeset studio:function-auth-internal-session-find runOnChange:true splitStatements:false stripComments:false
--comment: Who the session belongs to and what they may do now. No row when it is not valid. Changes nothing.
set local role auth_owner;

create or replace function auth_internal.session_find(p_token_hash bytea)
    returns table (user_id uuid, login text, name text, must_change_password boolean, permissions text[])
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
           )
    from auth.sessions as s
    join auth.users as u on u.id = s.user_id
    where s.token_hash = p_token_hash
      and s.ended_at is null
      and s.last_used_at > now() - interval '8 hours'
      and s.created_at > now() - interval '7 days'
      and u.is_active
$$;

grant execute on function auth_internal.session_find to studio_gateway, studio_crm, studio_delivery;

reset role;
