--liquibase formatted sql

--changeset studio:function-jobs-internal-task-start runOnChange:true splitStatements:false stripComments:false
--comment: Starts an attempt, or returns nothing when there is nothing to do. The message says how many attempts there were before it,
--comment: so the same message again, or an old one, starts nothing.
set local role app_owner;

create or replace function jobs_internal.task_start(p_task_id uuid, p_attempt integer)
    returns table (run_id uuid, kind text, subject_id uuid, actor_id uuid)
    language sql
    volatile
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    with started as (
        -- The worker gives up after 2 minutes, so after 3 it is not there any more.
        update jobs.tasks as t
        set status = 'running', attempts = t.attempts + 1, send_at = now() + interval '3 minutes'
        where t.id = p_task_id and t.attempts = p_attempt and t.status in ('waiting', 'published')
        returning t.id, t.attempts, t.kind, t.subject_id, t.actor_id
    ), run as (
        insert into jobs.task_runs (task_id, attempt)
        select s.id, s.attempts from started as s
        returning id
    )
    select run.id, s.kind::text, s.subject_id, s.actor_id from started as s, run
$$;

grant execute on function jobs_internal.task_start to app;

reset role;
