--liquibase formatted sql

--changeset studio:function-billing-refuse-issued runOnChange:true splitStatements:false stripComments:false
--comment: Guards what was issued from everybody, also from the owner of the tables and from a mistake in a procedure.
set local role billing_owner;

create or replace function billing.refuse_issued() returns trigger
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_row jsonb := to_jsonb(coalesce(old, new));
begin
    -- A line and a row of VAT are asked about their invoice.
    if tg_op = 'TRUNCATE' or v_row ->> 'number' is not null
        or exists (
            select from billing.invoices as i
            -- Both, so that a line cannot be moved to an issued invoice either.
            where i.id in ((to_jsonb(old) ->> 'invoice_id')::uuid, (to_jsonb(new) ->> 'invoice_id')::uuid) and i.number is not null) then
        raise exception 'This invoice is issued, so it never changes. Correct it instead.' using errcode = 'U1931';
    end if;
    return coalesce(new, old);
end
$$;

reset role;
