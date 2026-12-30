--liquibase formatted sql

--changeset studio:view-crm-app-people runOnChange:true splitStatements:false stripComments:false
--comment: Names for lists and histories, and who can be given a lead.
set local role crm_owner;

create or replace view crm_app.people as
select p.id, p.name, p.is_active,
       p.is_active and exists (
           select 1 from auth_internal.people_permissions as pp
           where pp.user_id = p.id and pp.permission = 'leads.manage'
       ) as can_own_leads
from auth_internal.people as p;

reset role;
