--liquibase formatted sql

--changeset studio:function-crm-feed-billing-client-changes-waiting runOnChange:true splitStatements:false stripComments:false
--comment: For how many seconds the oldest change has been waiting for billing. Zero when nothing waits.
set local role crm_owner;

create or replace function crm_feed.billing_client_changes_waiting() returns double precision
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    select coalesce(extract(epoch from now() - min(c.created_at)), 0)::double precision
    from crm.client_changes as c
    where c.consumer = 'billing' and c.taken_at is null
$$;

grant execute on function crm_feed.billing_client_changes_waiting to studio_billing;

reset role;
