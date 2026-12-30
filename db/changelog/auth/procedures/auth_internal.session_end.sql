--liquibase formatted sql

--changeset studio:procedure-auth-internal-session-end runOnChange:true splitStatements:false stripComments:false
--comment: Signs out. Works at once in every service, because each of them asks about the session.
set local role auth_owner;

create or replace procedure auth_internal.session_end(p_token_hash bytea)
    language sql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    update auth.sessions set ended_at = now() where token_hash = p_token_hash and ended_at is null
$$;

grant execute on procedure auth_internal.session_end to studio_gateway;

reset role;
