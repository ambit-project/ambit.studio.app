--liquibase formatted sql

--changeset studio:procedure-jobs-internal-task-fail runOnChange:true splitStatements:false stripComments:false
--comment: The attempt did not work. The next one starts after 30 seconds, then 2, 8 and 32 minutes. After the last one the task stays
--comment: as failed. Does nothing when the attempt is already over.
set local role app_owner;

create or replace procedure jobs_internal.task_fail(p_run_id uuid, p_error_code text, p_error text)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_task_id uuid := (select r.task_id from jobs.task_runs as r where r.id = p_run_id);
    v_next timestamptz;
begin
    perform from jobs.tasks as t where t.id = v_task_id for update;
    update jobs.task_runs as r
    set finished_at = clock_timestamp(), error_code = p_error_code, error = p_error
    where r.id = p_run_id and r.finished_at is null
    returning now() + interval '30 seconds' * power(4, least(r.attempt, 4) - 1) into v_next;
    if not found then
        return;
    end if;
    update jobs.tasks as t
    set status = case when t.attempts < t.max_attempts then 'waiting' else 'failed' end, due_at = v_next, send_at = v_next
    where t.id = v_task_id;
end
$$;

grant execute on procedure jobs_internal.task_fail to app;

reset role;
