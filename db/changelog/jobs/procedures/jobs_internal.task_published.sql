--liquibase formatted sql

--changeset studio:procedure-jobs-internal-task-published runOnChange:true splitStatements:false stripComments:false
--comment: RabbitMQ has confirmed that it has the message. The worker may have been faster, and then nothing changes.
set local role app_owner;

create or replace procedure jobs_internal.task_published(p_task_id uuid, p_attempt integer)
    language sql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    -- Sent again when nobody has started it for so long. The second message does no harm.
    update jobs.tasks as t
    set status = 'published', send_at = now() + interval '10 minutes'
    where t.id = p_task_id and t.attempts = p_attempt and t.status = 'waiting'
$$;

grant execute on procedure jobs_internal.task_published to app;

reset role;
