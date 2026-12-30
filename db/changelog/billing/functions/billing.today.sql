--liquibase formatted sql

--changeset studio:function-billing-today runOnChange:true splitStatements:false stripComments:false
--comment: The present day in Poland, also when the server is somewhere else.
set local role billing_owner;

create or replace function billing.today() returns date
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    select (now() at time zone 'Europe/Warsaw')::date
$$;

-- Views call it with the rights of the one who asks.
grant execute on function billing.today() to studio_billing;

reset role;
