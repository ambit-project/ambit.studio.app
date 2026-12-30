--liquibase formatted sql

--changeset studio:function-crm-lead-move runOnChange:true splitStatements:false stripComments:false
--comment: The only place that changes a stage, so each change is in the history. Returns the new version.
set local role crm_owner;

create or replace function crm.lead_move(p_lead crm.leads, p_stage text, p_lost_reason text default null) returns bigint
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_row_version bigint;
begin
    update crm.leads
    set stage = p_stage,
        lost_reason = p_lost_reason,
        closed_at = case when p_stage in ('won', 'lost') then now() end
    where id = p_lead.id;
    insert into crm.lead_stage_history (lead_id, from_stage, to_stage, actor_id)
    values (p_lead.id, p_lead.stage, p_stage, auth_internal.actor_id());

    select l.xmin::text::bigint into v_row_version from crm.leads as l where l.id = p_lead.id;
    return v_row_version;
end
$$;

reset role;
