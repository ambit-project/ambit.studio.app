--liquibase formatted sql

--changeset studio:procedure-jobs-internal-task-fail runOnChange:true splitStatements:false stripComments:false
--comment: The attempt did not work. The next one starts after 30 seconds, then 2, 8 and 32 minutes, and from the beginning when a
--comment: person lets it be tried again. After the last one the task stays
--comment: as failed, and also at once when another attempt would end in the same way. Does nothing when the attempt is over.
set local role app_owner;

-- The earlier one, without the last parameter, would stay next to this one.
drop procedure if exists jobs_internal.task_fail(uuid, text, text);

create or replace procedure jobs_internal.task_fail(p_run_id uuid, p_error_code text, p_error text, p_is_final boolean default false)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_task_id uuid := (select r.task_id from jobs.task_runs as r where r.id = p_run_id);
    v_earlier integer;
    v_next timestamptz;
begin
    -- Attempts from before the last retry.
    select t.max_attempts - k.max_attempts into v_earlier
    from jobs.tasks as t
    join jobs.task_kinds as k on k.code = t.kind
    where t.id = v_task_id
    for update of t;
    update jobs.task_runs as r
    set finished_at = clock_timestamp(), error_code = p_error_code, error = p_error
    where r.id = p_run_id and r.finished_at is null
    returning now() + interval '30 seconds' * power(4, least(greatest(r.attempt - v_earlier, 1), 4) - 1) into v_next;
    if not found then
        return;
    end if;
    update jobs.tasks as t
    set status = case when t.attempts < t.max_attempts and not p_is_final then 'waiting' else 'failed' end, due_at = v_next, send_at = v_next
    where t.id = v_task_id;
end
$$;

grant execute on procedure jobs_internal.task_fail to app;

reset role;
