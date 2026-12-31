--liquibase formatted sql

--changeset studio:function-billing-app-payment-preview runOnChange:true splitStatements:false stripComments:false
--comment: Which invoices a payment would cover, before somebody saves it. What no row takes, waits for the next invoice.
set local role app_owner;

create or replace function billing_app.payment_preview(p_client_id uuid, p_currency_code text, p_amount numeric)
    returns table (invoice_id uuid, number text, due_on date, unpaid numeric, covers numeric)
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    with queue as (
        -- How much the invoices that are due earlier take first. The order is the same as in billing.invoice_balances.
        select b.invoice_id, b.due_on, b.gross - b.paid as unpaid,
               sum(b.gross - b.paid) over (order by b.due_on, b.invoice_id) - (b.gross - b.paid) as earlier
        from billing.invoice_balances(billing.today()) as b
        where b.client_id = p_client_id and b.currency_code = p_currency_code and b.gross > b.paid
    )
    select q.invoice_id, i.number::text, q.due_on, q.unpaid, least(q.unpaid, p_amount - q.earlier)
    from queue as q
    join billing.invoices as i on i.id = q.invoice_id
    where p_amount > q.earlier
    order by q.due_on, q.invoice_id
$$;
comment on function billing_app.payment_preview is 'Which unpaid invoices a payment would cover, before it is saved. The ones that
    are due first go first. covers is how much each of them gets. When the amount is bigger than all of them together, the rest
    waits for the next invoice. It saves nothing.';

reset role;
