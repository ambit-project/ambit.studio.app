--liquibase formatted sql

--changeset studio:view-crm-app-leads runOnChange:true splitStatements:false stripComments:false
--comment: Leads that the person may see. ?q= looks into the title and the name of the company, through crm.lead_search,
--comment: because a table with row-level security cannot use a trigram index.
set local role app_owner;

create or replace view crm_app.leads as
select l.id, l.title, l.company_id, c.name as company_name, l.owner_id, p.name as owner_name, l.stage,
       l.estimated_value, l.currency_code, l.lost_reason, l.closed_at, l.created_at,
       (
           select min(a.starts_at) from crm.activities as a where a.lead_id = l.id and a.done_at is null
       ) as next_step_at,
       l.xmin::text::bigint as row_version,
       s.search_text
from crm.leads as l
join crm.companies as c on c.id = l.company_id
left join auth_internal.people as p on p.id = l.owner_id
left join crm.lead_search as s on s.lead_id = l.id;
-- It was searched before.
comment on column crm_app.leads.company_name is null;
comment on column crm_app.leads.search_text is '@search';
comment on view crm_app.leads is '@tool Leads (chances to sell) that the person may see. stage is new, contacted, offer, won or lost.
    closedAt is when a lead was won or lost, and is empty for an open one. nextStepAt is the nearest planned activity.
    Do not add values in different currencies.';

reset role;
