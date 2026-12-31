--liquibase formatted sql

--changeset studio:view-jobs-app-task-kinds runOnChange:true splitStatements:false stripComments:false
--comment: How each kind of work is doing, also one that has never been ordered. An attempt that was repeated is not a failure of
--comment: the task. Times are of attempts that did the work, without waiting: the last one, and all from the last 7 days.
set local role app_owner;

create or replace view jobs_app.task_kinds as
select k.code, k.name, c.done_count, c.failed_count, c.waiting_count, c.waiting_since,
       e.error as last_error, e.finished_at as last_error_at,
       l.took_ms as last_ms, w.average_ms, w.p95_ms
from jobs.task_kinds as k
cross join lateral (
    select count(*) filter (where t.status = 'done') as done_count,
           count(*) filter (where t.status = 'failed') as failed_count,
           count(*) filter (where t.status in ('waiting', 'published', 'running')) as waiting_count,
           min(coalesce(t.retried_at, t.created_at)) filter (where t.status in ('waiting', 'published', 'running')) as waiting_since
    from jobs.tasks as t
    where t.kind = k.code
) as c
left join lateral (
    select r.error, r.finished_at
    from jobs.task_runs as r
    join jobs.tasks as t on t.id = r.task_id
    where t.kind = k.code and r.error is not null
    order by r.finished_at desc
    limit 1
) as e on true
left join lateral (
    select round(extract(epoch from r.finished_at - r.started_at) * 1000)::integer as took_ms
    from jobs.task_runs as r
    join jobs.tasks as t on t.id = r.task_id
    where t.kind = k.code and r.finished_at is not null and r.error is null
    order by r.finished_at desc
    limit 1
) as l on true
cross join lateral (
    select round(avg(d.ms))::integer as average_ms,
           round(percentile_cont(0.95) within group (order by d.ms))::integer as p95_ms
    from (
        select extract(epoch from r.finished_at - r.started_at)::double precision * 1000 as ms
        from jobs.task_runs as r
        join jobs.tasks as t on t.id = r.task_id
        where t.kind = k.code and r.error is null and r.finished_at >= now() - interval '7 days'
    ) as d
) as w;
comment on view jobs_app.task_kinds is 'How each kind of work in the background is doing, also one that has never been needed.
    waitingCount has also what is being done now, and waitingSince is empty when nothing waits. lastMs, averageMs and p95Ms are
    times of successful attempts in milliseconds, the last two from 7 days. lastError stays after the next success, so look at
    lastErrorAt.';

reset role;
