--liquibase formatted sql

--changeset studio:view-audit-app-changes runOnChange:true splitStatements:false stripComments:false
--comment: Every change in every area. Without the permission there are no rows, also when a service asks for them directly.
set local role app_owner;

create or replace view audit_app.changes as
select h.id, h.changed_at, h.actor_id, p.name as actor_name,
       h.table_schema::varchar(63) as table_schema, h.table_name::varchar(63) as table_name, h.row_id,
       -- Only when it is in this entry. An area may not look into the tables of another.
       coalesce(h.after ->> 'name', h.before ->> 'name', h.after ->> 'title', h.before ->> 'title',
                h.after ->> 'number', h.before ->> 'number') as record_name,
       (case when h.before = '{}' then 'added' when h.after = '{}' then 'removed' else 'changed' end)::varchar(10) as kind,
       h.before, h.after, h.source
from audit.change_log as h
left join auth_internal.people as p on p.id = h.actor_id
-- In a query of its own, so it is asked once and not for each row.
where (select auth_internal.has_permission('audit.view'));

reset role;
