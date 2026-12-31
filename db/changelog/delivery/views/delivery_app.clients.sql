--liquibase formatted sql

--changeset studio:view-delivery-app-clients runOnChange:true splitStatements:false stripComments:false
--comment: Clients of the CRM, as they are known here. ?q= looks into the name.
set local role app_owner;

create or replace view delivery_app.clients as
select c.id, c.name, c.is_active,
       (select count(*) from delivery.projects as p where p.client_id = c.id) as projects_count
from delivery.clients as c;
comment on column delivery_app.clients.name is '@search';
comment on view delivery_app.clients is 'Clients for whom projects can be made. They come from the CRM and are changed there. A
    project can be added only for one with isActive true. projectsCount is of all projects, also closed ones.';

reset role;
