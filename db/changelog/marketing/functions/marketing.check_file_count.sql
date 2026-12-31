--liquibase formatted sql

--changeset studio:function-marketing-check-file-count runOnChange:true splitStatements:false stripComments:false
--comment: Whoever calls it has locked the request, so nobody adds another file at the same time.
set local role app_owner;

create or replace function marketing.check_file_count(p_request_id uuid) returns void
    language plpgsql
    stable
    set search_path = pg_catalog, pg_temp
as $$
begin
    if (select count(*) from marketing.request_files as f where f.request_id = p_request_id) >= 10 then
        raise exception 'A request can have at most 10 files.' using errcode = 'U1972';
    end if;
end
$$;

reset role;
