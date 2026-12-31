--liquibase formatted sql

--changeset studio:view-crm-app-notes runOnChange:true splitStatements:false stripComments:false
--comment: Notes about companies.
set local role app_owner;

create or replace view crm_app.notes as
select n.id, n.company_id, n.body, n.author_id, p.name as author_name, n.created_at
from crm.notes as n
left join auth_internal.people as p on p.id = n.author_id;
comment on view crm_app.notes is '@tool Notes about companies, written by people of our company. Filter by companyId and take the newest
    first with sort=createdAt and desc=true.';

reset role;
