--liquibase formatted sql

--changeset studio:procedure-marketing-app-request-file-delete runOnChange:true splitStatements:false stripComments:false
--comment: For good. The file itself is deleted by the worker, so a storage that is down does not stop anybody.
set local role app_owner;

create or replace procedure marketing_app.request_file_delete(p_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    -- Somebody without the permission does not learn whether the file exists.
    v_actor_id uuid := auth_internal.require_permission('marketing.work');
    v_request_id uuid;
    v_file_key uuid;
begin
    select f.request_id into v_request_id from marketing.request_files as f where f.id = p_id;
    if not found then
        raise exception 'This file does not exist.' using errcode = 'U1453';
    end if;
    perform marketing.work_lock(v_request_id, 'in_progress');

    delete from marketing.request_files as f where f.id = p_id returning f.file_key into v_file_key;
    -- Nothing when somebody else was faster, and then the file is already ordered to be deleted.
    if found then
        perform jobs.task_enqueue('marketing_file_delete', v_file_key);
    end if;
end
$$;
comment on procedure marketing_app.request_file_delete is 'Deletes a file for good. Only the person who works on the request may
    do it, while it is in progress.';

reset role;
