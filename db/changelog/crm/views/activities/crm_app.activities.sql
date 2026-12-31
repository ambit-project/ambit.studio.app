--liquibase formatted sql

--changeset studio:view-crm-app-activities runOnChange:true splitStatements:false stripComments:false
--comment: What people have to do and have done. is_open is a filter for lists: what is late is open and started before now.
set local role app_owner;

create or replace view crm_app.activities as
select a.id, a.kind, a.title, a.assignee_id, p.name as assignee_name, a.company_id, c.name as company_name,
       a.lead_id, l.title as lead_title, a.starts_at, a.ends_at, a.done_at, a.xmin::text::bigint as row_version,
       a.done_at is null as is_open
from crm.activities as a
left join crm.companies as c on c.id = a.company_id
left join crm.leads as l on l.id = a.lead_id
left join auth_internal.people as p on p.id = a.assignee_id;
comment on view crm_app.activities is '@tool Planned and finished work of people. kind is task, call, meeting or follow_up. What is overdue has
    isOpen=true and startsAt before the present moment, so also earlier today.';

reset role;
