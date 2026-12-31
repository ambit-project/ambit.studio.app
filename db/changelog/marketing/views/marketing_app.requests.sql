--liquibase formatted sql

--changeset studio:view-marketing-app-requests runOnChange:true splitStatements:false stripComments:false
--comment: All requests, for everybody who may enter. ?q= looks into the title. The day is counted in Poland.
set local role app_owner;

create or replace view marketing_app.requests as
select r.id, r.kind, r.channel, r.title, r.description, r.due_on, r.status, r.ordered_by, o.name as ordered_by_name,
       r.assignee_id, a.name as assignee_name, r.result, r.created_at, r.closed_at, r.xmin::text::bigint as row_version,
       r.closed_at is null and r.due_on < marketing.today() as is_late
from marketing.requests as r
left join auth_internal.people as o on o.id = r.ordered_by
left join auth_internal.people as a on a.id = r.assignee_id;
comment on column marketing_app.requests.title is '@search';
comment on column marketing_app.requests.is_late is 'Still open after its day.';
comment on view marketing_app.requests is 'What sales orders from marketing. Everybody who may enter this module sees all of them.
    kind is campaign or social_post, and only a post has a channel: linkedin, facebook, instagram or other. status is new,
    in_progress, in_review, done or cancelled. assigneeId is empty until somebody takes the request. result is what marketing
    handed in. isLate means still open after dueOn, by the day in Poland.';

reset role;
