--liquibase formatted sql

--changeset studio:function-jobs-internal-tasks-take runOnChange:true splitStatements:false stripComments:false
--comment: Tasks to send to RabbitMQ, also those that got lost on the way or together with a worker. Two callers never get the same one.
set local role app_owner;

create or replace function jobs_internal.tasks_take(p_limit integer)
    returns table (task_id uuid, attempt integer, queue text)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    -- The worker has disappeared. It was an attempt, or a task that kills the worker would come back forever.
    with lost as (
        select t.id from jobs.tasks as t
        where t.status = 'running' and t.send_at <= now()
        order by t.send_at
        limit p_limit
        for update skip locked
    ), closed as (
        update jobs.task_runs as r
        set finished_at = now(), error_code = 'interrupted', error = 'The worker stopped before it was done.'
        from lost
        where r.task_id = lost.id and r.finished_at is null
    )
    update jobs.tasks as t
    set status = case when t.attempts < t.max_attempts then 'waiting' else 'failed' end, due_at = now(), send_at = now()
    from lost
    where t.id = lost.id;

    -- Nobody else takes them for 15 seconds, and no transaction stays open while RabbitMQ answers.
    return query
    update jobs.tasks as t
    set status = 'waiting',
        due_at = case when t.status = 'published' then now() else t.due_at end,
        send_at = now() + interval '15 seconds'
    from jobs.task_kinds as k
    where k.code = t.kind and t.id in (
        select w.id from jobs.tasks as w
        where w.status in ('waiting', 'published') and w.send_at <= now()
        order by w.send_at
        limit p_limit
        for update skip locked
    )
    returning t.id, t.attempts, k.queue::text;
end
$$;

grant execute on function jobs_internal.tasks_take to app;

reset role;
