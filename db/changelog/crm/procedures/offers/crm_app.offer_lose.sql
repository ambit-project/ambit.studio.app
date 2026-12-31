--liquibase formatted sql

--changeset studio:procedure-crm-app-offer-lose runOnChange:true splitStatements:false stripComments:false
--comment: The client does not want it. The lead stays as it is, because another offer may be better. Possible also when the lead is closed.
set local role app_owner;

create or replace procedure crm_app.offer_lose(
    p_id uuid, p_reason text, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('leads.manage');
    v_offer crm.offers;
    v_reason text;
begin
    if nullif(btrim(p_reason), '') is null then
        raise exception 'Write why it was lost.' using errcode = 'U1021', column = 'reason';
    end if;
    v_reason := crm.clean_text(p_reason, 'reason', 500);
    v_offer := crm.offer_lock(p_id, p_row_version);
    if v_offer.status <> 'sent' then
        raise exception 'Only an offer that has been sent can be lost.' using errcode = 'U1951';
    end if;
    p_row_version := crm.offer_move(p_id, 'lost', v_reason);
end
$$;
comment on procedure crm_app.offer_lose is 'The client does not want an offer that was sent. The reason is required. The lead
    stays as it is, because another offer may be better, and it may also be closed already.';

reset role;
