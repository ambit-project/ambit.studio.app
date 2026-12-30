--liquibase formatted sql

--changeset studio:procedure-auth-internal-account-set-active runOnChange:true splitStatements:false stripComments:false
--comment: Blocks a person or lets them in again. Blocking ends their sessions.
set local role auth_owner;

create or replace procedure auth_internal.account_set_active(p_id uuid, p_row_version bigint, p_is_active boolean)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_user auth.users;
begin
    perform auth_internal.require_permission('accounts.manage');
    v_user := auth_internal.account_lock(p_id, p_row_version);
    if v_user.is_active = p_is_active then
        return;
    end if;

    update auth.users set is_active = p_is_active where id = p_id;
    if not p_is_active then
        update auth.sessions set ended_at = now() where user_id = p_id and ended_at is null;
        perform auth_internal.require_administrator();
    end if;
end
$$;

grant execute on procedure auth_internal.account_set_active to studio_gateway;

reset role;
