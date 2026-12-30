--liquibase formatted sql

--changeset studio:function-jobs-task-error runOnChange:true splitStatements:false stripComments:false
--comment: Why the last work of this kind about one thing was given up. Null when it is done, or when there are attempts left. Views of
--comment: other areas show it, so it is a text for people.
set local role app_owner;

create or replace function jobs.task_error(p_kind text, p_subject_id uuid) returns text
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    select r.error::text
    from (
        select t.id, t.status, t.attempts from jobs.tasks as t
        where t.subject_id = p_subject_id and t.kind = p_kind
        order by t.id desc
        limit 1
    ) as last
    join jobs.task_runs as r on r.task_id = last.id and r.attempt = last.attempts
    where last.status = 'failed'
$$;

-- Views call it with the rights of the one who asks.
grant execute on function jobs.task_error to app;

reset role;
