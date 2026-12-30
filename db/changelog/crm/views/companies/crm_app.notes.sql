--liquibase formatted sql

--changeset studio:view-crm-app-notes runOnChange:true splitStatements:false stripComments:false
--comment: Notes about companies.
set local role crm_owner;

create or replace view crm_app.notes as
select n.id, n.company_id, n.body, n.author_id, p.name as author_name, n.created_at
from crm.notes as n
left join auth_internal.people as p on p.id = n.author_id;

reset role;
