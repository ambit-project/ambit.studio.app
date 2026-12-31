--liquibase formatted sql

--changeset studio:view-crm-app-sales-actions runOnChange:true splitStatements:false stripComments:false
--comment: What people have done. can_delete is for the button: the rule itself is in action_delete.
set local role app_owner;

create or replace view crm_app.sales_actions as
select a.id, a.kind, a.user_id, p.name as user_name, a.company_id, c.name as company_name, a.lead_id, l.title as lead_title,
       a.activity_id, a.comment, a.happened_at, a.created_at,
       (select auth_internal.has_permission('leads.all'))
           or (a.user_id = (select auth_internal.actor_id())
               and (a.created_at at time zone 'Europe/Warsaw')::date = (now() at time zone 'Europe/Warsaw')::date) as can_delete
from crm.sales_actions as a
join crm.companies as c on c.id = a.company_id
left join crm.leads as l on l.id = a.lead_id
left join auth_internal.people as p on p.id = a.user_id;
comment on view crm_app.sales_actions is '@tool Calls, e-mails and meetings that people have already made. kind is call, email or
    meeting. What is only planned is in activities.';

reset role;
