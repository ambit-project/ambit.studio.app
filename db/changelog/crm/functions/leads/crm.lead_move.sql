--liquibase formatted sql

--changeset studio:function-crm-lead-move runOnChange:true splitStatements:false stripComments:false
--comment: The only place that changes a stage, so each change is in the history. Returns the new version.
set local role app_owner;

create or replace function crm.lead_move(p_lead crm.leads, p_stage text, p_lost_reason text default null) returns bigint
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_row_version bigint;
begin
    update crm.leads
    set stage = p_stage,
        -- Without a reason it clears the old one, when a lost lead is opened again.
        lost_reason = p_lost_reason,
        -- Null for an open stage, because the case has no else.
        closed_at = case when p_stage in ('won', 'lost') then now() end
    where id = p_lead.id;
    insert into crm.lead_stage_history (lead_id, from_stage, to_stage, actor_id)
    values (p_lead.id, p_lead.stage, p_stage, auth_internal.actor_id());
    if p_stage in ('won', 'lost') then
        perform crm.offer_mails_withdraw(p_lead.id);
    end if;

    select l.xmin::text::bigint into v_row_version from crm.leads as l where l.id = p_lead.id;
    return v_row_version;
end
$$;

reset role;
