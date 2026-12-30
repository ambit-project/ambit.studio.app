--liquibase formatted sql

--changeset studio:procedure-auth-internal-session-open runOnChange:true splitStatements:false stripComments:false
--comment: Opens a session after the password was compared. Checks the account again, because time has passed.
set local role auth_owner;

-- Before the browser was remembered.
drop procedure if exists auth_internal.session_open(uuid, text, bytea, inet, out boolean);

create or replace procedure auth_internal.session_open(
    p_user_id uuid, p_password_hash text, p_token_hash bytea, p_address inet, p_browser text,
    out p_opened boolean)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_login text;
begin
    -- Locks the person: blocking them at the same moment waits and then ends this session as well.
    select u.login into v_login
    from auth.users as u
    where u.id = p_user_id and u.password_hash = p_password_hash and u.is_active
    for update;

    p_opened := found and not auth_internal.login_is_paused(v_login);
    if p_opened then
        insert into auth.sessions (token_hash, user_id, address, browser)
        values (p_token_hash, p_user_id, p_address, left(p_browser, 400));
        insert into auth.sign_in_attempts (login, user_id, address, browser, succeeded)
        values (v_login, p_user_id, p_address, left(p_browser, 400), true);
    end if;
end
$$;

grant execute on procedure auth_internal.session_open to studio_gateway;

reset role;
