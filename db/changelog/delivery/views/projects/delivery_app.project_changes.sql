--liquibase formatted sql

--changeset studio:view-delivery-app-project-changes runOnChange:true splitStatements:false stripComments:false
--comment: The history of a project.
set local role app_owner;

create or replace view delivery_app.project_changes as
select h.id, h.row_id as project_id, h.before, h.after, h.actor_id, p.name as actor_name, h.changed_at, h.source
from audit.change_log as h
join delivery.projects as t on t.id = h.row_id
left join auth_internal.people as p on p.id = h.actor_id
where h.table_schema = 'delivery' and h.table_name = 'projects';
comment on view delivery_app.project_changes is 'Who changed which fields of projects. Filter by projectId. before is empty for
    something added. source is agent when an agent did it on behalf of the person.';

reset role;
