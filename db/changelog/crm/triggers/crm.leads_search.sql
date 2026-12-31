--liquibase formatted sql

--changeset studio:trigger-crm-leads-search runOnChange:true splitStatements:false stripComments:false
--comment: The text to find a lead by, also for the leads that were there before.
set local role app_owner;

create or replace trigger leads_search
    after insert or update of title, company_id on crm.leads
    for each row execute function crm.lead_search_keep();

-- Here and not with the table, so that no lead added in between is left out. With "force" the owner would see no leads, without an
-- error.
alter table crm.leads no force row level security;
insert into crm.lead_search (lead_id, company_id, title, company_name)
select l.id, l.company_id, l.title, c.name
from crm.leads as l
join crm.companies as c on c.id = l.company_id
on conflict (lead_id) do nothing;
alter table crm.leads force row level security;

reset role;
