--liquibase formatted sql

--changeset studio:view-jobs-app-failed-tasks runOnChange:true splitStatements:false stripComments:false
--comment: Tasks that were given up, with the reason of the last attempt.
set local role app_owner;

create or replace view jobs_app.failed_tasks as
select t.id, t.kind, k.name as kind_name, t.actor_id, p.name as actor_name, t.attempts, t.created_at,
       r.finished_at as failed_at, r.error_code, r.error
from jobs.tasks as t
join jobs.task_kinds as k on k.code = t.kind
join jobs.task_runs as r on r.task_id = t.id and r.attempt = t.attempts
left join auth_internal.people as p on p.id = t.actor_id
where t.status = 'failed';
comment on view jobs_app.failed_tasks is 'Work in the background that was given up after all its attempts. error is the reason of
    the last one, and actorName is the person whose action ordered the work. A task that is tried again leaves this list.';

reset role;
