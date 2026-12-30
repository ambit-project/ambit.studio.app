--liquibase formatted sql

--changeset studio:function-crm-feed-billing-client-changes-take runOnChange:true splitStatements:false stripComments:false
--comment: The same for billing, with what has to be on an invoice.
set local role crm_owner;

create or replace function crm_feed.billing_client_changes_take(p_limit integer)
    returns table (
        client_id uuid, version integer, name text, is_active boolean, tax_id text, address text, country_code text, email text)
    language sql
    volatile
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    update crm.client_changes as c
    set taken_at = now()
    where c.id in (
        select w.id from crm.client_changes as w
        where w.consumer = 'billing' and w.taken_at is null
        order by w.id
        limit p_limit
        for update skip locked
    )
    returning c.client_id, c.version, c.name::text, c.is_active, c.tax_id::text, c.address::text, c.country_code::text, c.email::text
$$;

grant execute on function crm_feed.billing_client_changes_take to studio_billing;

reset role;
