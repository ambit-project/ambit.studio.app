--liquibase formatted sql

--changeset studio:function-billing-charge-text runOnChange:true splitStatements:false stripComments:false
--comment: How a charge is called on an invoice. The last day is written, not the first one after it.
set local role billing_owner;

create or replace function billing.charge_text(p_charge billing.charges) returns text
    language sql
    immutable
    set search_path = pg_catalog, pg_temp
as $$
    select p_charge.name
        || case when p_charge.domain_name <> p_charge.name then ' (' || p_charge.domain_name || ')' else '' end
        || coalesce(', ' || to_char(lower(p_charge.period), 'FMDD Mon YYYY') || ' - '
            || to_char(upper(p_charge.period) - 1, 'FMDD Mon YYYY'), '')
$$;

reset role;
