--liquibase formatted sql

--changeset studio:function-jobs-internal-tasks-waiting runOnChange:true splitStatements:false stripComments:false
--comment: For how many seconds the oldest task has been waiting for RabbitMQ. Zero when nothing waits.
set local role app_owner;

create or replace function jobs_internal.tasks_waiting() returns double precision
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    select coalesce(extract(epoch from now() - min(t.due_at)), 0)::double precision
    from jobs.tasks as t
    where t.status = 'waiting' and t.due_at <= now()
$$;

grant execute on function jobs_internal.tasks_waiting to app;

reset role;
