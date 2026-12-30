--liquibase formatted sql

--changeset studio:procedure-auth-internal-sign-in-failed runOnChange:true splitStatements:false stripComments:false
--comment: Remembers a wrong password. Also for an unknown login, so nothing differs. Old attempts are removed on the way.
set local role auth_owner;

create or replace procedure auth_internal.sign_in_failed(p_login text, p_address inet)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    delete from auth.sign_in_attempts where attempted_at < now() - interval '30 days';
    -- Attempts during a pause do not prolong it.
    if not auth_internal.login_is_paused(p_login) then
        insert into auth.sign_in_attempts (login, address, succeeded) values (left(p_login, 100), p_address, false);
    end if;
end
$$;

grant execute on procedure auth_internal.sign_in_failed to studio_gateway;

reset role;
