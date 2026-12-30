--liquibase formatted sql

--changeset studio:function-auth-internal-login-is-paused runOnChange:true splitStatements:false stripComments:false
--comment: Five wrong passwords since the last good one pause signing in, until the oldest of them is 15 minutes old.
set local role auth_owner;

create or replace function auth_internal.login_is_paused(p_login text) returns boolean
    language sql
    stable
    set search_path = pg_catalog, pg_temp
as $$
    select count(*) >= 5
    from auth.sign_in_attempts as a
    where lower(a.login) = lower(p_login)
      and not a.succeeded
      and a.attempted_at > now() - interval '15 minutes'
      and a.id > coalesce(
          (select max(g.id) from auth.sign_in_attempts as g where lower(g.login) = lower(p_login) and g.succeeded), 0)
$$;

reset role;
