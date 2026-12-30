--liquibase formatted sql

--changeset studio:function-auth-internal-is-open-session runOnChange:true splitStatements:false stripComments:false
--comment: How long a session lives. The only place that says it.
set local role auth_owner;

create or replace function auth_internal.is_open_session(p_session auth.sessions) returns boolean
    language sql
    stable
    set search_path = pg_catalog, pg_temp
as $$
    select p_session.ended_at is null
       and p_session.last_used_at > now() - interval '8 hours'
       and p_session.created_at > now() - interval '7 days'
$$;

reset role;
