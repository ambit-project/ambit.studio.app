--liquibase formatted sql

--changeset studio:procedure-auth-internal-account-create-first runOnChange:true splitStatements:false stripComments:false
--comment: The first administrator, only when there is nobody yet. The new person is the actor of their own creation.
set local role auth_owner;

create or replace procedure auth_internal.account_create_first(
    p_id uuid, p_login text, p_name text, p_password_hash text, out p_created boolean)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    -- A second instance waits here and then sees the account of the first one.
    perform pg_advisory_xact_lock(hashtext('studio.administrators'));

    p_created := not exists (select 1 from auth.users);
    if p_created then
        perform auth_internal.account_check(null, p_login, p_name, array['admin']);
        perform set_config('app.actor_id', p_id::text, true);
        insert into auth.users (id, login, name, password_hash, must_change_password)
        values (p_id, btrim(p_login), btrim(p_name), p_password_hash, false);
        insert into auth.user_roles (user_id, role) values (p_id, 'admin');
    end if;
end
$$;

grant execute on procedure auth_internal.account_create_first to studio_gateway;

reset role;
