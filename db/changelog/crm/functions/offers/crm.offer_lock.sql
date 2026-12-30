--liquibase formatted sql

--changeset studio:function-crm-offer-lock runOnChange:true splitStatements:false stripComments:false
--comment: The offer as somebody has seen it, together with its lead. The lead is locked first everywhere, so two people cannot wait for
--comment: each other, and only one offer of a lead changes at a time.
set local role app_owner;

create or replace function crm.offer_lock(p_id uuid, p_row_version bigint) returns crm.offers
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_offer crm.offers;
    v_row_version bigint;
begin
    perform from crm.leads as l where l.id = (select o.lead_id from crm.offers as o where o.id = p_id) for update;
    select o.xmin::text::bigint into v_row_version from crm.offers as o where o.id = p_id for update;
    if not found then
        raise exception 'This offer does not exist.' using errcode = 'U1431';
    end if;
    if v_row_version is distinct from p_row_version then
        raise exception 'Someone changed this offer in the meantime. Reload it and try again.' using errcode = 'U1901';
    end if;
    -- A new statement, so it sees what somebody has saved while this one was waiting.
    select o.* into v_offer from crm.offers as o where o.id = p_id;
    return v_offer;
end
$$;

reset role;
