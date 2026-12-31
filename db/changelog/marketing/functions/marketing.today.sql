--liquibase formatted sql

--changeset studio:function-marketing-today runOnChange:true splitStatements:false stripComments:false
--comment: The present day in Poland, also when the server is somewhere else.
set local role app_owner;

create or replace function marketing.today() returns date
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    select (now() at time zone 'Europe/Warsaw')::date
$$;

-- Views call it with the rights of the one who asks.
grant execute on function marketing.today() to app;

reset role;
