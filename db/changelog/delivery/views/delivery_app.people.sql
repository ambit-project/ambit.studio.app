--liquibase formatted sql

--changeset studio:view-delivery-app-people runOnChange:true splitStatements:false stripComments:false
--comment: Names for lists and histories, and who can lead a project.
set local role delivery_owner;

create or replace view delivery_app.people as
select p.id, p.name, p.is_active,
       p.is_active and exists (
           select 1 from auth_internal.people_permissions as pp
           where pp.user_id = p.id and pp.permission = 'projects.manage'
       ) as can_lead_projects
from auth_internal.people as p;

reset role;
