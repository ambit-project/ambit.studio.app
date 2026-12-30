--liquibase formatted sql

--changeset studio:function-auth-internal-profile-sessions runOnChange:true splitStatements:false stripComments:false
--comment: Where a person is signed in now. The hash only says which of the sessions asks.
set local role auth_owner;

create or replace function auth_internal.profile_sessions(p_user_id uuid, p_token_hash bytea)
    returns table (
        id uuid, address text, browser text, created_at timestamptz, last_used_at timestamptz, is_current boolean)
    language plpgsql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    perform auth_internal.profile_access(p_user_id);
    return query
        select s.id, host(s.address), s.browser::text, s.created_at, s.last_used_at, s.token_hash = p_token_hash
        from auth.sessions as s
        -- The function checks ended_at too. It is repeated here, because the index of open sessions needs to see the condition.
        where s.user_id = p_user_id and s.ended_at is null and auth_internal.is_open_session(s)
        order by s.token_hash = p_token_hash desc, s.last_used_at desc, s.id;
end
$$;

grant execute on function auth_internal.profile_sessions to studio_gateway;

reset role;
