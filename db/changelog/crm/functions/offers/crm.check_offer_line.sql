--liquibase formatted sql

--changeset studio:function-crm-check-offer-line runOnChange:true splitStatements:false stripComments:false
--comment: What a line of an offer needs. More digits than the table keeps are refused, not rounded in silence.
set local role app_owner;

create or replace function crm.check_offer_line(p_quantity numeric, p_unit_price numeric) returns void
    language plpgsql
    immutable
    set search_path = pg_catalog, pg_temp
as $$
begin
    if p_quantity is null or p_quantity <= 0 or p_quantity > 999999 or p_quantity <> round(p_quantity, 3) then
        raise exception 'Enter a quantity above 0, up to 999 999, with at most 3 decimal places.'
            using errcode = 'U1081', column = 'quantity';
    end if;
    if p_unit_price is null or p_unit_price not between 0 and 999999999 or p_unit_price <> round(p_unit_price, 4) then
        raise exception 'Enter a price from 0 to 999 999 999, with at most 4 decimal places.'
            using errcode = 'U1082', column = 'unit_price';
    end if;
end
$$;

reset role;
