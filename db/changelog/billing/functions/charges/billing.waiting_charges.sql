--liquibase formatted sql

--changeset studio:function-billing-waiting-charges runOnChange:true splitStatements:false stripComments:false
--comment: What is on no invoice and was not skipped.
set local role billing_owner;

create or replace function billing.waiting_charges() returns setof billing.charges
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    select h.*
    from billing.charges as h
    where not exists (select from billing.invoice_lines as l where l.charge_id = h.id)
      and not exists (select from billing.skipped_charges as s where s.charge_id = h.id)
$$;

-- Views call it with the rights of the one who asks.
grant execute on function billing.waiting_charges() to studio_billing;

reset role;
