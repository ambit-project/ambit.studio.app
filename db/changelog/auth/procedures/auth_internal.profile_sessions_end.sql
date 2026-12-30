--liquibase formatted sql

--changeset studio:procedure-auth-internal-profile-sessions-end runOnChange:true splitStatements:false stripComments:false
--comment: Signs a person out in one place, or without p_session_id everywhere except the session that asks.
set local role auth_owner;

create or replace procedure auth_internal.profile_sessions_end(p_user_id uuid, p_session_id uuid, p_token_hash bytea)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    perform auth_internal.profile_access(p_user_id);
    -- A session that has already ended is a success, and one of somebody else is not touched.
    update auth.sessions as s
    set ended_at = now()
    where s.user_id = p_user_id
      and s.ended_at is null
      and case when p_session_id is null then s.token_hash is distinct from p_token_hash else s.id = p_session_id end;
end
$$;

grant execute on procedure auth_internal.profile_sessions_end to studio_gateway;

reset role;
