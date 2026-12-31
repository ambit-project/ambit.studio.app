--liquibase formatted sql

--changeset studio:procedure-marketing-internal-request-file-add runOnChange:true splitStatements:false stripComments:false
--comment: The gateway has already saved the file. Not in the API, because a browser must not choose the key or the type of a file.
set local role app_owner;

create or replace procedure marketing_internal.request_file_add(p_request_id uuid, p_file_key uuid, p_name text, p_content_type text, p_size integer, out p_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    perform marketing.work_lock(p_request_id, 'in_progress');
    perform marketing.check_file_count(p_request_id);

    insert into marketing.request_files (request_id, file_key, name, content_type, size, added_by)
    values (p_request_id, p_file_key, marketing.clean_file_name(p_name, p_content_type), p_content_type, p_size,
            auth_internal.actor_id())
    returning id into p_id;
end
$$;

grant execute on procedure marketing_internal.request_file_add to app;

reset role;
