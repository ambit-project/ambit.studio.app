--liquibase formatted sql

--changeset studio:view-crm-app-lead-stage-history runOnChange:true splitStatements:false stripComments:false
--comment: How a lead went through its stages.
set local role crm_owner;

create or replace view crm_app.lead_stage_history as
select h.id, h.lead_id, h.from_stage, h.to_stage, h.actor_id, p.name as actor_name, h.changed_at
from crm.lead_stage_history as h
left join auth_internal.people as p on p.id = h.actor_id;

reset role;
