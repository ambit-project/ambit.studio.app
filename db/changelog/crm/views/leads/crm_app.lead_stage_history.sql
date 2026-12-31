--liquibase formatted sql

--changeset studio:view-crm-app-lead-stage-history runOnChange:true splitStatements:false stripComments:false
--comment: How a lead went through its stages.
set local role app_owner;

create or replace view crm_app.lead_stage_history as
select h.id, h.lead_id, h.from_stage, h.to_stage, h.actor_id, p.name as actor_name, h.changed_at
from crm.lead_stage_history as h
left join auth_internal.people as p on p.id = h.actor_id;
comment on view crm_app.lead_stage_history is 'How the leads that the person may see went through their stages, one row for each
    step. Filter by leadId. fromStage is empty in the first step, when the lead was added.';

reset role;
