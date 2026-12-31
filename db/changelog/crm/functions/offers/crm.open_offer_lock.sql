--liquibase formatted sql

--changeset studio:function-crm-open-offer-lock runOnChange:true splitStatements:false stripComments:false
--comment: The same, for changes that need an open lead and one status. While the offer is being sent, nothing changes.
set local role app_owner;

create or replace function crm.open_offer_lock(p_id uuid, p_row_version bigint, p_status text) returns crm.offers
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_offer crm.offers := crm.offer_lock(p_id, p_row_version);
begin
    if exists (select from crm.leads as l where l.id = v_offer.lead_id and l.closed_at is not null) then
        raise exception 'This lead is closed. Open it again to change it.' using errcode = 'U1911';
    end if;
    if v_offer.status <> p_status then
        raise exception '%', case p_status
            when 'draft' then 'Only a draft can be changed.'
            when 'approved' then 'This is possible only with an approved offer that has not been sent.'
            else 'Only an offer that has been sent can be won.' end
            using errcode = 'U1951';
    end if;
    if p_status = 'approved' and crm.offer_is_sending(p_id) then
        raise exception 'This offer is being sent. Wait until it is done.' using errcode = 'U1957';
    end if;
    return v_offer;
end
$$;

reset role;
