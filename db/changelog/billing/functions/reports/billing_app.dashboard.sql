--liquibase formatted sql

--changeset studio:function-billing-app-dashboard runOnChange:true splitStatements:false stripComments:false
--comment: What waits for the accountant, in each currency that has anything.
set local role app_owner;

create or replace function billing_app.dashboard()
    returns table (
        currency_code text, waiting_count bigint, waiting_net numeric, drafts_count bigint, overdue_count bigint, overdue numeric,
        received_this_month numeric)
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    with facts as (
        select h.currency_code::text as currency_code, 'waiting' as kind, h.net_price as amount
        from billing.waiting_charges() as h
        union all
        select i.currency_code, 'draft', i.gross from billing.invoices as i where i.number is null
        union all
        select b.currency_code, 'overdue', b.gross - b.paid
        from billing.invoice_balances(billing.today()) as b
        where b.due_on < billing.today() and b.gross > b.paid
        union all
        select p.currency_code, 'received', p.amount
        from billing.payments as p
        where p.withdrawn_at is null and p.received_on >= date_trunc('month', billing.today())
    )
    select f.currency_code,
           count(*) filter (where f.kind = 'waiting'), coalesce(sum(f.amount) filter (where f.kind = 'waiting'), 0),
           count(*) filter (where f.kind = 'draft'),
           count(*) filter (where f.kind = 'overdue'), coalesce(sum(f.amount) filter (where f.kind = 'overdue'), 0),
           coalesce(sum(f.amount) filter (where f.kind = 'received'), 0)
    from facts as f
    group by f.currency_code
    order by f.currency_code = 'PLN' desc, f.currency_code
$$;
comment on function billing_app.dashboard is 'What waits for the accountant, one row for each currency that has anything: charges
    to invoice (net), drafts, invoices after their day (what is still unpaid, gross) and payments received since the first day of
    this month.';

reset role;
