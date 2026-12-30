--liquibase formatted sql

--changeset studio:function-auth-internal-actor-id runOnChange:true splitStatements:false stripComments:false
--comment: The person on whose behalf the transaction runs. Null when nobody was set.
set local role app_owner;

create or replace function auth_internal.actor_id() returns uuid
    language sql
    stable
    set search_path = pg_catalog, pg_temp
as $$
    -- Set by the service at the start of each transaction. Without the setting it is null and not an error, because of "true".
    select nullif(current_setting('app.actor_id', true), '')::uuid
$$;

grant execute on function auth_internal.actor_id to app;

reset role;
