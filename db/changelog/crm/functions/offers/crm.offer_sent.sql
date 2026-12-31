--liquibase formatted sql

--changeset studio:function-crm-offer-sent runOnChange:true splitStatements:false stripComments:false
--comment: The client has the offer. The first one that is sent moves its lead forward. Returns the new version. Whoever calls it has
--comment: locked the lead and the offer.
set local role app_owner;

create or replace function crm.offer_sent(p_offer crm.offers, p_sent_at timestamptz default now()) returns bigint
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_row_version bigint := crm.offer_move(p_offer.id, 'sent', p_sent_at => p_sent_at);
begin
    perform crm.lead_move(l, 'offer') from crm.leads as l where l.id = p_offer.lead_id and l.stage in ('new', 'contacted');
    return v_row_version;
end
$$;

reset role;
