--liquibase formatted sql

--changeset studio:view-marketing-app-request-changes runOnChange:true splitStatements:false stripComments:false
--comment: The history of the fields of a request, and of its files and links, also of those that were deleted.
set local role app_owner;

create or replace view marketing_app.request_changes as
select h.id, t.id as request_id, h.before - 'request_id' as before, h.after - 'request_id' as after, h.actor_id,
       p.name as actor_name, h.changed_at, h.source
from audit.change_log as h
join marketing.requests as t
    on t.id = case when h.table_name = 'requests' then h.row_id
                   else coalesce(h.after ->> 'request_id', h.before ->> 'request_id')::uuid end
left join auth_internal.people as p on p.id = h.actor_id
where h.table_schema = 'marketing' and h.table_name in ('requests', 'request_files', 'request_links');
comment on view marketing_app.request_changes is 'Who changed which fields of requests, their files and links, also of those that
    were deleted. Filter by requestId. before is empty for something added, and after for something deleted. source is agent when
    an agent did it on behalf of the person.';

reset role;
