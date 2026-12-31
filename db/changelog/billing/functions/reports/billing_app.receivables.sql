--liquibase formatted sql

--changeset studio:function-billing-app-receivables runOnChange:true splitStatements:false stripComments:false
--comment: Who has not paid yet and for how long, on a given day. Without a day it is today. Each currency is a row of its own.
set local role app_owner;

create or replace function billing_app.receivables(p_as_of date default null)
    returns table (
        client_id uuid, client_name text, currency_code text, not_due numeric, days_30 numeric, days_60 numeric, days_90 numeric,
        older numeric, total numeric, overpaid numeric)
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    with day as (
        select coalesce(p_as_of, billing.today()) as as_of
    ), owed as (
        select b.client_id, b.currency_code, sum(b.gross) as gross,
               coalesce(sum(b.gross - b.paid) filter (where b.due_on >= d.as_of), 0) as not_due,
               coalesce(sum(b.gross - b.paid) filter (where d.as_of - b.due_on between 1 and 30), 0) as days_30,
               coalesce(sum(b.gross - b.paid) filter (where d.as_of - b.due_on between 31 and 60), 0) as days_60,
               coalesce(sum(b.gross - b.paid) filter (where d.as_of - b.due_on between 61 and 90), 0) as days_90,
               coalesce(sum(b.gross - b.paid) filter (where d.as_of - b.due_on > 90), 0) as older,
               sum(b.gross - b.paid) as total
        from day as d
        cross join lateral billing.invoice_balances(d.as_of) as b
        group by b.client_id, b.currency_code
    ), received as (
        select p.client_id, p.currency_code::text as currency_code, sum(p.amount) as total
        from day as d
        join billing.payments as p on p.received_on <= d.as_of
        where p.withdrawn_at is null
        group by p.client_id, p.currency_code
    ), both_sides as (
        -- A client can also have only a payment, before the first invoice.
        select client_id, currency_code, coalesce(o.not_due, 0) as not_due, coalesce(o.days_30, 0) as days_30,
               coalesce(o.days_60, 0) as days_60, coalesce(o.days_90, 0) as days_90, coalesce(o.older, 0) as older,
               coalesce(o.total, 0) as total, greatest(0, coalesce(r.total, 0) - coalesce(o.gross, 0)) as overpaid
        from owed as o
        full join received as r using (client_id, currency_code)
    )
    select s.client_id, c.name::text, s.currency_code, s.not_due, s.days_30, s.days_60, s.days_90, s.older, s.total, s.overpaid
    from both_sides as s
    join billing.clients as c on c.id = s.client_id
    where s.total > 0 or s.overpaid > 0
    order by s.total - s.not_due desc, c.name, s.currency_code
$$;
comment on function billing_app.receivables is 'Who has not paid yet, one row for each client and currency, as it was on the day
    asOf or today when it is left out. notDue is still within its time, days30 is late by 1 to 30 days, days60 by 31 to 60, days90
    by 61 to 90, and older by more. overpaid is what the client has paid above all invoices.';

reset role;
