--liquibase formatted sql

--changeset studio:procedure-crm-app-offer-mark-sent runOnChange:true splitStatements:false stripComments:false
--comment: The client got it in another way, e.g. on paper. The first offer that is sent moves its lead forward.
set local role app_owner;

create or replace procedure crm_app.offer_mark_sent(
    p_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('leads.manage');
    v_offer crm.offers := crm.open_offer_lock(p_id, p_row_version, 'approved');
begin
    perform crm.offer_valid_check(v_offer);
    p_row_version := crm.offer_move(p_id, 'sent');
    perform crm.lead_move(l, 'offer') from crm.leads as l where l.id = v_offer.lead_id and l.stage in ('new', 'contacted');
end
$$;

reset role;
