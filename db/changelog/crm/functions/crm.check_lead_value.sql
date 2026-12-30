--liquibase formatted sql

--changeset studio:function-crm-check-lead-value runOnChange:true splitStatements:false stripComments:false
--comment: The value and the currency of a lead.
set local role crm_owner;

create or replace function crm.check_lead_value(p_value numeric, p_currency_code text) returns void
    language plpgsql
    immutable
    set search_path = pg_catalog, pg_temp
as $$
begin
    if p_value is null or p_value not between 0 and 999999999999 then
        raise exception 'Enter a value from 0 to 999 999 999 999.' using errcode = 'U1024', column = 'estimated_value';
    end if;
    if p_currency_code is null or p_currency_code not in ('PLN', 'EUR', 'USD') then
        raise exception 'Choose PLN, EUR or USD.' using errcode = 'U1025', column = 'currency_code';
    end if;
end
$$;

reset role;
