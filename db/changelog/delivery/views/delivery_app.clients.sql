--liquibase formatted sql

--changeset studio:view-delivery-app-clients runOnChange:true splitStatements:false stripComments:false
--comment: Clients of the CRM, as they are known here. ?q= looks into the name.
set local role delivery_owner;

create or replace view delivery_app.clients as
select c.id, c.name, c.is_active,
       (select count(*) from delivery.projects as p where p.client_id = c.id) as projects_count
from delivery.clients as c;
comment on column delivery_app.clients.name is '@search';

reset role;
