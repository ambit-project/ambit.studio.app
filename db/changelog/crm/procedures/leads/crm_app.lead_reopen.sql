--liquibase formatted sql

--changeset studio:procedure-crm-app-lead-reopen runOnChange:true splitStatements:false stripComments:false
--comment: Back to the stage before closing. The company stays a client, and the sale leaves the report.
set local role app_owner;

create or replace procedure crm_app.lead_reopen(p_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_lead crm.leads;
    v_stage text;
begin
    perform auth_internal.require_permission('leads.manage');
    v_lead := crm.lead_lock(p_id, p_row_version);
    if v_lead.closed_at is null then
        raise exception 'This lead is open.' using errcode = 'U1914';
    end if;
    -- The last change of a closed lead is always the closing, so where it came from is where it returns.
    select h.from_stage into v_stage
    from crm.lead_stage_history as h
    where h.lead_id = p_id
    order by h.id desc
    limit 1;
    p_row_version := crm.lead_move(v_lead, v_stage);
end
$$;
comment on procedure crm_app.lead_reopen is 'Opens a won or lost lead again, in the stage from which it was closed. The reason of
    losing is cleared, and a sale leaves the sales report. The company stays a client.';

reset role;
