--liquibase formatted sql

--changeset studio:function-auth-internal-profile-find runOnChange:true splitStatements:false stripComments:false
--comment: Who a person is and what they may do.
set local role auth_owner;

create or replace function auth_internal.profile_find(p_user_id uuid)
    returns table (
        id uuid, login text, name text, roles text[], permissions text[], is_active boolean, created_at timestamptz,
        avatar uuid)
    language plpgsql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    perform auth_internal.profile_access(p_user_id);
    return query
        select u.id, u.login::text, u.name::text,
               array(select ur.role::text from auth.user_roles as ur where ur.user_id = u.id order by 1),
               array(
                   select distinct rp.permission::text
                   from auth.user_roles as ur
                   join auth.role_permissions as rp on rp.role = ur.role
                   where ur.user_id = u.id
                   order by 1
               ),
               u.is_active, u.created_at, a.file_key
        from auth.users as u
        left join auth.avatars as a on a.user_id = u.id
        where u.id = p_user_id;
end
$$;

grant execute on function auth_internal.profile_find to studio_gateway;

reset role;
