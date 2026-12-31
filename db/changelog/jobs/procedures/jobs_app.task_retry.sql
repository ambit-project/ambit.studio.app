--liquibase formatted sql

--changeset studio:procedure-jobs-app-task-retry runOnChange:true splitStatements:false stripComments:false
--comment: A failed task gets as many attempts as at the beginning, the first one now. Without a version: only its status matters, and a
--comment: second click finds it changed. The worker asks again whether the work is still needed.
set local role app_owner;

create or replace procedure jobs_app.task_retry(p_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('jobs.manage');
    v_status text;
begin
    select t.status into v_status from jobs.tasks as t where t.id = p_id for update;
    if not found then
        raise exception 'This task does not exist.' using errcode = 'U1441';
    end if;
    if v_status <> 'failed' then
        raise exception 'This task has not failed, or somebody is already trying it again.' using errcode = 'U1961';
    end if;
    update jobs.tasks as t
    set status = 'waiting', max_attempts = t.attempts + k.max_attempts, due_at = now(), send_at = now(),
        retried_at = now(), retried_by = v_actor_id
    from jobs.task_kinds as k
    where t.id = p_id and k.code = t.kind;
end
$$;
comment on procedure jobs_app.task_retry is 'Tries a failed task again from now, with as many attempts as at the beginning. It is
    refused when the task has not failed, or when somebody is already trying it again.';

reset role;
