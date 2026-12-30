--liquibase formatted sql

--changeset studio:procedure-jobs-internal-task-finish runOnChange:true splitStatements:false stripComments:false
--comment: The task is done. Called in the transaction that writes its result, so neither exists without the other. A worker that was
--comment: too slow and has lost the task is refused, and its result is gone.
set local role app_owner;

create or replace procedure jobs_internal.task_finish(p_run_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_task_id uuid := (select r.task_id from jobs.task_runs as r where r.id = p_run_id);
begin
    -- The task before its attempt, in the same order as everywhere.
    perform from jobs.tasks as t where t.id = v_task_id for update;
    update jobs.task_runs as r set finished_at = clock_timestamp() where r.id = p_run_id and r.finished_at is null;
    if not found then
        raise exception 'This attempt is already over.' using errcode = 'U0003';
    end if;
    update jobs.tasks as t set status = 'done' where t.id = v_task_id;
end
$$;

grant execute on procedure jobs_internal.task_finish to app;

reset role;
