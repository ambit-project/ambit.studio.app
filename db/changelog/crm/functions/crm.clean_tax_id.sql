--liquibase formatted sql

--changeset studio:function-crm-clean-tax-id runOnChange:true splitStatements:false stripComments:false
--comment: Digits of a Polish NIP. People also write it with dashes, spaces and PL.
set local role crm_owner;

create or replace function crm.clean_tax_id(p_value text) returns text
    language plpgsql
    immutable
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_value text := nullif(regexp_replace(upper(p_value), '^\s*PL|[\s-]', '', 'g'), '');
begin
    if v_value is null then
        return null;
    end if;
    -- The tenth digit checks the nine before it. A remainder of 10 is never given out.
    if v_value !~ '^[0-9]{10}$' or (
        select sum(substr(v_value, i, 1)::integer * (array[6, 5, 7, 2, 3, 4, 5, 6, 7])[i]) % 11
        from generate_series(1, 9) as i
    ) <> right(v_value, 1)::integer then
        raise exception 'This is not a valid tax number (NIP).' using errcode = 'U1061', column = 'tax_id';
    end if;
    return v_value;
end
$$;

reset role;
