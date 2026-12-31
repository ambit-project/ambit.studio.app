--liquibase formatted sql

--changeset studio:function-marketing-internal-request-file runOnChange:true splitStatements:false stripComments:false
--comment: Where a file is, for a person who may see requests. Nothing when the request has no such file.
set local role app_owner;

create or replace function marketing_internal.request_file(p_request_id uuid, p_id uuid)
    returns table (file_key uuid, name text, content_type text, size integer)
    language plpgsql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    perform auth_internal.require_permission('marketing.view');
    return query
    select f.file_key, f.name::text, f.content_type::text, f.size
    from marketing.request_files as f
    where f.id = p_id and f.request_id = p_request_id;
end
$$;

grant execute on function marketing_internal.request_file to app;

reset role;
