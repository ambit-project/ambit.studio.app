--liquibase formatted sql

--changeset studio:function-billing-payment-days runOnChange:true splitStatements:false stripComments:false
--comment: How many days this client has to pay an invoice.
set local role billing_owner;

create or replace function billing.payment_days(p_client_id uuid) returns integer
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    select coalesce((select t.payment_days from billing.client_terms as t where t.client_id = p_client_id), 14)
$$;

-- Views call it with the rights of the one who asks.
grant execute on function billing.payment_days(uuid) to studio_billing;

reset role;
