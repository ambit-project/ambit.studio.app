--liquibase formatted sql

--changeset studio:function-auth-internal-session-use runOnChange:true splitStatements:false stripComments:false
--comment: For a browser: the same as session_find, and it prolongs the session. Writes at most once a minute. A key is not a
--comment: session, so it does not open the pages and the whole API.
set local role app_owner;

create or replace function auth_internal.session_use(p_token_hash bytea)
    returns table (user_id uuid, login text, name text, must_change_password boolean, permissions text[])
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    return query
        select f.user_id, f.login, f.name, f.must_change_password, f.permissions
        from auth_internal.session_find(p_token_hash) as f
        where not f.is_agent;
    if found then
        update auth.sessions as s
        set last_used_at = now()
        where s.token_hash = p_token_hash and s.last_used_at < now() - interval '1 minute';
    end if;
end
$$;

grant execute on function auth_internal.session_use to app;

reset role;
