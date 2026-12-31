--liquibase formatted sql

--changeset studio:view-crm-app-leads-without-next-step runOnChange:true splitStatements:false stripComments:false
--comment: Open leads that nobody plans to do anything about.
set local role app_owner;

create or replace view crm_app.leads_without_next_step as
select l.id, l.title, l.company_id, l.company_name, l.owner_id, l.owner_name, l.stage, l.created_at
from crm_app.leads as l
where l.closed_at is null and l.next_step_at is null;
comment on view crm_app.leads_without_next_step is '@tool Open leads that the person may see and for which nobody has planned anything.';

reset role;
