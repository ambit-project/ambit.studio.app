--liquibase formatted sql

--changeset studio:procedure-crm-app-offer-win runOnChange:true splitStatements:false stripComments:false
--comment: The client agrees, also a day too late. Wins the lead with the value of the offer, in one transaction.
set local role app_owner;

create or replace procedure crm_app.offer_win(
    p_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('leads.manage');
    v_offer crm.offers := crm.open_offer_lock(p_id, p_row_version, 'sent');
    v_lead_version bigint;
begin
    -- Possible after a won lead was opened again.
    if exists (select from crm.offers as o where o.lead_id = v_offer.lead_id and o.status = 'won') then
        raise exception 'Another offer of this lead is already won.' using errcode = 'U1955';
    end if;
    p_row_version := crm.offer_move(p_id, 'won');

    update crm.leads as l
    set estimated_value = v_offer.net, currency_code = v_offer.currency_code
    where l.id = v_offer.lead_id;
    -- The version from a moment ago, because this transaction has just written it. Nobody else can: the lead is locked.
    select l.xmin::text::bigint into v_lead_version from crm.leads as l where l.id = v_offer.lead_id;
    call crm_app.lead_win(v_offer.lead_id, v_lead_version);
end
$$;
comment on procedure crm_app.offer_win is 'The client has accepted an offer that was sent, also after validUntil. The lead has to
    be open. It gets the value and the currency of the offer and is won, so a new client may come out of it. One lead can have
    only one won offer.';

reset role;
