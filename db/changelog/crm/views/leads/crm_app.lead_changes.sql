--liquibase formatted sql

--changeset studio:view-crm-app-lead-changes runOnChange:true splitStatements:false stripComments:false
--comment: The history of a lead. The join with the table hides what the person may not see.
set local role app_owner;

create or replace view crm_app.lead_changes as
select h.id, h.row_id as lead_id, h.before, h.after, h.actor_id, p.name as actor_name, h.changed_at, h.source
from audit.change_log as h
join crm.leads as t on t.id = h.row_id
left join auth_internal.people as p on p.id = h.actor_id
where h.table_schema = 'crm' and h.table_name = 'leads';
comment on view crm_app.lead_changes is 'Who changed which fields of the leads that the person may see. Filter by leadId. before
    is empty for something added. source is agent when an agent did it on behalf of the person.';

reset role;
