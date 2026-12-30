--liquibase formatted sql

--changeset studio:procedure-auth-internal-sign-in-failed runOnChange:true splitStatements:false stripComments:false
--comment: Remembers a wrong password. Also for an unknown login, so nothing differs. Old attempts are removed on the way.
set local role auth_owner;

-- Before the browser was remembered.
drop procedure if exists auth_internal.sign_in_failed(text, inet);

create or replace procedure auth_internal.sign_in_failed(p_login text, p_address inet, p_browser text)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    delete from auth.sign_in_attempts where attempted_at < now() - interval '30 days';
    -- Attempts during a pause do not prolong it.
    if not auth_internal.login_is_paused(p_login) then
        insert into auth.sign_in_attempts (login, user_id, address, browser, succeeded)
        values (
            left(p_login, 100), (select u.id from auth.users as u where lower(u.login) = lower(p_login)), p_address,
            left(p_browser, 400), false);
    end if;
end
$$;

grant execute on procedure auth_internal.sign_in_failed to studio_gateway;

reset role;
