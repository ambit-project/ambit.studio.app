--liquibase formatted sql

--changeset studio:view-delivery-app-project-status-history runOnChange:true splitStatements:false stripComments:false
--comment: How a project went through its states.
set local role delivery_owner;

create or replace view delivery_app.project_status_history as
select h.id, h.project_id, h.from_status, h.to_status, h.actor_id, p.name as actor_name, h.changed_at
from delivery.project_status_history as h
left join auth_internal.people as p on p.id = h.actor_id;

reset role;
