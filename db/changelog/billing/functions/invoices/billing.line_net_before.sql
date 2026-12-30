--liquibase formatted sql

--changeset studio:function-billing-line-net-before runOnChange:true splitStatements:false stripComments:false
--comment: What was already invoiced in this line: the first invoice with all its issued corrections. Zero for a line that corrects nothing.
set local role billing_owner;

create or replace function billing.line_net_before(p_corrected_line_id uuid) returns numeric
    language sql
    stable
    set search_path = pg_catalog, pg_temp
as $$
    select coalesce(sum(l.net), 0)
    from billing.invoice_lines as l
    join billing.invoices as i on i.id = l.invoice_id
    where p_corrected_line_id in (l.id, l.corrected_line_id) and i.number is not null
$$;

reset role;
