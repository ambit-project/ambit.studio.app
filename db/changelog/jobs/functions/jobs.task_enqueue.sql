--liquibase formatted sql

--changeset studio:function-jobs-task-enqueue runOnChange:true splitStatements:false stripComments:false
--comment: Orders a piece of work. The only thing here that other areas may use. When their transaction is rolled back, the task is gone.
set local role app_owner;

create or replace function jobs.task_enqueue(p_kind text, p_subject_id uuid) returns uuid
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.actor_id();
    v_id uuid;
begin
    if v_actor_id is null then
        raise exception 'No actor in this transaction.' using errcode = 'U0001';
    end if;

    insert into jobs.tasks (kind, subject_id, actor_id, max_attempts)
    select k.code, p_subject_id, v_actor_id, k.max_attempts
    from jobs.task_kinds as k
    where k.code = p_kind
    returning id into v_id;

    if v_id is null then
        raise exception 'There is no kind of task "%".', p_kind using errcode = 'U0002';
    end if;
    return v_id;
end
$$;

reset role;
