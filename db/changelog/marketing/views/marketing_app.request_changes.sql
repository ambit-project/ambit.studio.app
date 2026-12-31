--liquibase formatted sql

--changeset studio:view-marketing-app-request-changes runOnChange:true splitStatements:false stripComments:false
--comment: The history of the fields of a request.
set local role app_owner;

create or replace view marketing_app.request_changes as
select h.id, h.row_id as request_id, h.before, h.after, h.actor_id, p.name as actor_name, h.changed_at
from audit.change_log as h
join marketing.requests as t on t.id = h.row_id
left join auth_internal.people as p on p.id = h.actor_id
where h.table_schema = 'marketing' and h.table_name = 'requests';

reset role;
