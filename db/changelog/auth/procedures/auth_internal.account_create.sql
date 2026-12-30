--liquibase formatted sql

--changeset studio:procedure-auth-internal-account-create runOnChange:true splitStatements:false stripComments:false
--comment: A new person with a temporary password.
set local role auth_owner;

create or replace procedure auth_internal.account_create(
    p_login text, p_name text, p_roles text[], p_password_hash text, out p_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    perform auth_internal.require_permission('accounts.manage');
    perform auth_internal.account_check(null, p_login, p_name, p_roles);

    insert into auth.users (login, name, password_hash, must_change_password)
    values (btrim(p_login), btrim(p_name), p_password_hash, true)
    returning id into p_id;
    insert into auth.user_roles (user_id, role) select distinct p_id, r from unnest(p_roles) as r;
end
$$;

grant execute on procedure auth_internal.account_create to studio_gateway;

reset role;
