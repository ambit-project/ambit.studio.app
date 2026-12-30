--liquibase formatted sql

--changeset studio:function-billing-invoice-balances runOnChange:true splitStatements:false stripComments:false
--comment: What is paid of each invoice on a given day. Payments cover the invoices that are due first, and what is left waits for the next
--comment: one. Corrections change the amount of their invoice. Nothing of it is saved, so any day in the past gives the right answer too.
set local role billing_owner;

create or replace function billing.invoice_balances(p_as_of date)
    returns table (invoice_id uuid, client_id uuid, currency_code text, due_on date, gross numeric, paid numeric)
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    with received as (
        select p.client_id, p.currency_code, sum(p.amount) as total
        from billing.payments as p
        where p.withdrawn_at is null and p.received_on <= p_as_of
        group by p.client_id, p.currency_code
    ), corrected as (
        select i.corrected_invoice_id, sum(i.gross) as gross
        from billing.invoices as i
        where i.kind = 'correction' and i.issued_on <= p_as_of
        group by i.corrected_invoice_id
    ), payable as (
        select i.id, i.client_id, i.currency_code, i.due_on, i.gross + coalesce(c.gross, 0) as gross
        from billing.invoices as i
        left join corrected as c on c.corrected_invoice_id = i.id
        where i.kind = 'invoice' and i.issued_on <= p_as_of
    ), queue as (
        -- How much has to be paid before this invoice gets anything.
        select y.*, sum(y.gross) over (partition by y.client_id, y.currency_code order by y.due_on, y.id) - y.gross as earlier
        from payable as y
    )
    select q.id, q.client_id, q.currency_code::text, q.due_on, q.gross,
           least(q.gross, greatest(0, coalesce(r.total, 0) - q.earlier))
    from queue as q
    left join received as r on r.client_id = q.client_id and r.currency_code = q.currency_code
$$;

-- Views call it with the rights of the one who asks.
grant execute on function billing.invoice_balances(date) to studio_billing;

reset role;
