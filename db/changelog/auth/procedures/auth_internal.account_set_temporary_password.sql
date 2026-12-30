--liquibase formatted sql

--changeset studio:procedure-auth-internal-account-set-temporary-password runOnChange:true splitStatements:false stripComments:false
--comment: Gives a new temporary password. Whoever knew the old one is signed out.
set local role auth_owner;

create or replace procedure auth_internal.account_set_temporary_password(
    p_id uuid, p_row_version bigint, p_password_hash text)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_user auth.users;
begin
    perform auth_internal.require_permission('accounts.manage');
    v_user := auth_internal.account_lock(p_id, p_row_version);

    update auth.users set password_hash = p_password_hash, must_change_password = true where id = p_id;
    update auth.sessions set ended_at = now() where user_id = p_id and ended_at is null;
    -- The new password should work at once, also after five wrong ones.
    delete from auth.sign_in_attempts where lower(login) = lower(v_user.login) and not succeeded;
end
$$;

grant execute on procedure auth_internal.account_set_temporary_password to studio_gateway;

reset role;
