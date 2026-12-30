--liquibase formatted sql

--changeset studio:function-billing-charge-lock runOnChange:true splitStatements:false stripComments:false
--comment: A charge, together with its client. Making drafts locks the client too, so skipping and invoicing never happen at once.
set local role billing_owner;

create or replace function billing.charge_lock(p_id uuid) returns billing.charges
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_charge billing.charges;
begin
    select h.* into v_charge from billing.charges as h where h.id = p_id;
    if not found then
        raise exception 'This charge does not exist.' using errcode = 'U1423';
    end if;
    perform 1 from billing.clients as c where c.id = v_charge.client_id for update;
    return v_charge;
end
$$;

reset role;
