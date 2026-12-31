--liquibase formatted sql

--changeset studio:procedure-crm-app-lead-change-stage runOnChange:true splitStatements:false stripComments:false
--comment: Between the open stages, in any direction. Winning and losing need more than a stage.
set local role app_owner;

create or replace procedure crm_app.lead_change_stage(p_id uuid, p_stage text, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_lead crm.leads;
begin
    perform auth_internal.require_permission('leads.manage');
    if p_stage is null or p_stage not in ('new', 'contacted', 'offer') then
        raise exception 'Choose new, contacted or offer.' using errcode = 'U1027', column = 'stage';
    end if;
    v_lead := crm.open_lead_lock(p_id, p_row_version);
    if v_lead.stage <> p_stage then
        p_row_version := crm.lead_move(v_lead, p_stage);
    end if;
end
$$;
comment on procedure crm_app.lead_change_stage is '@tool Moves an open lead to the stage new, contacted or offer, in any direction.
    Winning and losing are for a person to do. Read the lead first and send its rowVersion.';

reset role;
