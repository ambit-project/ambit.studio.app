--liquibase formatted sql

--changeset studio:function-delivery-feed-charges-waiting runOnChange:true splitStatements:false stripComments:false
--comment: For how many seconds the oldest charge has been waiting for billing. Zero when nothing waits.
set local role delivery_owner;

create or replace function delivery_feed.charges_waiting() returns double precision
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    select coalesce(extract(epoch from now() - min(c.created_at)), 0)::double precision
    from delivery.charges as c
    where c.taken_at is null
$$;

grant execute on function delivery_feed.charges_waiting to studio_billing;

reset role;
