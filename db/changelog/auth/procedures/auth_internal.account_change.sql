--liquibase formatted sql

--changeset studio:procedure-auth-internal-account-change runOnChange:true splitStatements:false stripComments:false
--comment: Changes the login, the name and the roles together, as on the form. Works for the person from the next request.
set local role auth_owner;

create or replace procedure auth_internal.account_change(
    p_id uuid, p_row_version bigint, p_login text, p_name text, p_roles text[])
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_user auth.users;
    v_roles text[] := array(select distinct r from unnest(p_roles) as r order by 1);
begin
    perform auth_internal.require_permission('accounts.manage');
    v_user := auth_internal.account_lock(p_id, p_row_version);
    perform auth_internal.account_check(p_id, p_login, p_name, p_roles);
    if v_user.login = btrim(p_login) and v_user.name = btrim(p_name)
        and v_roles = array(select ur.role::text from auth.user_roles as ur where ur.user_id = p_id order by 1) then
        return;
    end if;

    -- Also when only the roles change, because the version of the account is the version of this row.
    update auth.users set login = btrim(p_login), name = btrim(p_name) where id = p_id;
    delete from auth.user_roles where user_id = p_id and role <> all (v_roles);
    insert into auth.user_roles (user_id, role) select p_id, r from unnest(v_roles) as r on conflict do nothing;
    perform auth_internal.require_administrator();
end
$$;

grant execute on procedure auth_internal.account_change to studio_gateway;

reset role;
