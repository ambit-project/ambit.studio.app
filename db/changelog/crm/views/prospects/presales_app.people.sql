--liquibase formatted sql

--changeset studio:view-presales-app-people runOnChange:true splitStatements:false stripComments:false
--comment: Names for the filters, and who can be given a prospect. Only people who work with prospects.
set local role app_owner;

create or replace view presales_app.people as
select p.id, p.name,
       exists (
           select 1 from auth_internal.people_permissions as pp
           where pp.user_id = p.id and pp.permission = 'prospects.take'
       ) as can_take
from auth_internal.people as p
where p.is_active and exists (
    select 1 from auth_internal.people_permissions as pp
    where pp.user_id = p.id and pp.permission = 'prospects.view'
);

reset role;
