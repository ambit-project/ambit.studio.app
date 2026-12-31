--liquibase formatted sql

--changeset studio:procedure-marketing-internal-request-file-check runOnChange:true splitStatements:false stripComments:false
--comment: Asked before the gateway reads the file, so a refusal leaves nothing in the storage. Adding checks it all again.
set local role app_owner;

create or replace procedure marketing_internal.request_file_check(p_request_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    perform marketing.work_lock(p_request_id, 'in_progress');
    perform marketing.check_file_count(p_request_id);
end
$$;

grant execute on procedure marketing_internal.request_file_check to app;

reset role;
