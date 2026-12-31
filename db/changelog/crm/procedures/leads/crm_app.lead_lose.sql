--liquibase formatted sql

--changeset studio:procedure-crm-app-lead-lose runOnChange:true splitStatements:false stripComments:false
--comment: Closes a lead that will not be a sale.
set local role app_owner;

create or replace procedure crm_app.lead_lose(p_id uuid, p_reason text, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_lead crm.leads;
    v_reason text;
begin
    perform auth_internal.require_permission('leads.manage');
    if nullif(btrim(p_reason), '') is null then
        raise exception 'Write why it was lost.' using errcode = 'U1021', column = 'reason';
    end if;
    v_reason := crm.clean_text(p_reason, 'reason', 500);
    v_lead := crm.open_lead_lock(p_id, p_row_version);
    p_row_version := crm.lead_move(v_lead, 'lost', v_reason);
end
$$;
comment on procedure crm_app.lead_lose is 'Closes an open lead as lost, with the reason. Offers of this lead that still wait to be
    mailed are not sent.';

reset role;
