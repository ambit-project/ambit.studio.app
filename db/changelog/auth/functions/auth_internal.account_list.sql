--liquibase formatted sql

--changeset studio:function-auth-internal-account-list runOnChange:true splitStatements:false stripComments:false
--comment: Everybody who has an account, for the person who manages accounts.
set local role auth_owner;

create or replace function auth_internal.account_list()
    returns table (
        id uuid, login text, name text, roles text[], is_active boolean, must_change_password boolean,
        last_sign_in_at timestamptz, row_version bigint)
    language plpgsql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    perform auth_internal.require_permission('accounts.manage');
    return query
        select u.id, u.login::text, u.name::text,
               array(select ur.role::text from auth.user_roles as ur where ur.user_id = u.id order by 1),
               u.is_active, u.must_change_password,
               (select max(s.created_at) from auth.sessions as s where s.user_id = u.id),
               u.xmin::text::bigint
        from auth.users as u
        order by lower(u.name), u.id;
end
$$;

grant execute on function auth_internal.account_list to studio_gateway;

reset role;
