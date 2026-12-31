--liquibase formatted sql

--changeset studio:function-billing-app-client-statement runOnChange:true splitStatements:false stripComments:false
--comment: Invoices, corrections and payments of a client in one currency, with the balance after each. Above zero the client has to pay.
set local role app_owner;

create or replace function billing_app.client_statement(p_client_id uuid, p_currency_code text)
    returns table (day date, kind text, document_id uuid, name text, charged numeric, paid numeric, balance numeric)
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    with entries as (
        select i.issued_on as day, i.kind::text as kind, i.id, i.number::text as name, i.gross as charged, 0::numeric as paid
        from billing.invoices as i
        where i.client_id = p_client_id and i.currency_code = p_currency_code and i.number is not null
        union all
        select p.received_on, 'payment', p.id, p.title::text, 0, p.amount
        from billing.payments as p
        where p.client_id = p_client_id and p.currency_code = p_currency_code and p.withdrawn_at is null
    )
    select e.day, e.kind, e.id, e.name, e.charged, e.paid,
           -- On one day payments come last, so the balance does not go below zero for no reason.
           sum(e.charged - e.paid) over (order by e.day, e.kind = 'payment', e.id)
    from entries as e
    order by e.day, e.kind = 'payment', e.id
$$;
comment on function billing_app.client_statement is 'Invoices, corrections and payments of one client in one currency, from the
    oldest, with the balance after each of them. A balance above zero is what the client has to pay. Drafts and withdrawn payments
    are not here. kind is invoice, correction or payment.';

reset role;
