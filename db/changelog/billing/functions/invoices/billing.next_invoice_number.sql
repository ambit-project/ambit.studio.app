--liquibase formatted sql

--changeset studio:function-billing-next-invoice-number runOnChange:true splitStatements:false stripComments:false
--comment: The next number of a series. Others who issue wait here until the end of the transaction, so no number is missing and the
--comment: dates go with the numbers.
set local role billing_owner;

create or replace function billing.next_invoice_number(p_series text, p_issued_on date) returns text
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_year integer := extract(year from p_issued_on);
    v_number integer;
begin
    insert into billing.invoice_numbers as n (series, year, last_number, last_issued_on)
    values (p_series, v_year, 1, p_issued_on)
    on conflict (series) do update
    set last_number = case when n.year = v_year then n.last_number + 1 else 1 end, year = v_year, last_issued_on = p_issued_on
    where n.last_issued_on <= p_issued_on
    returning last_number into v_number;
    -- The condition was false, so nothing was changed.
    if not found then
        raise exception 'The last one was issued on %. Choose this day or a later one.',
            (select to_char(n.last_issued_on, 'FMDD Mon YYYY') from billing.invoice_numbers as n where n.series = p_series)
            using errcode = 'U1932', column = 'issued_on';
    end if;
    return format('%s/%s/%s', p_series, v_year, lpad(v_number::text, greatest(4, length(v_number::text)), '0'));
end
$$;

reset role;
