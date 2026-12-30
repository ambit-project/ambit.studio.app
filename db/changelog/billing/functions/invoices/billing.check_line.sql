--liquibase formatted sql

--changeset studio:function-billing-check-line runOnChange:true splitStatements:false stripComments:false
--comment: What a line of an invoice needs. More digits than the table keeps are refused, not rounded in silence.
set local role billing_owner;

create or replace function billing.check_line(p_quantity numeric, p_unit_price numeric, p_vat_code text) returns void
    language plpgsql
    stable
    set search_path = pg_catalog, pg_temp
as $$
begin
    if p_quantity is null or p_quantity not between 0 and 999999 or p_quantity <> round(p_quantity, 3) then
        raise exception 'Enter a quantity from 0 to 999 999, with at most 3 decimal places.' using errcode = 'U1071', column = 'quantity';
    end if;
    if p_unit_price is null or p_unit_price not between 0 and 999999999 or p_unit_price <> round(p_unit_price, 4) then
        raise exception 'Enter a price from 0 to 999 999 999, with at most 4 decimal places.'
            using errcode = 'U1072', column = 'unit_price';
    end if;
    if not exists (select from billing.vat_rates as r where r.code = p_vat_code) then
        raise exception 'Choose a rate of VAT.' using errcode = 'U1073', column = 'vat_code';
    end if;
end
$$;

reset role;
