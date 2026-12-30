--liquibase formatted sql

--changeset studio:function-crm-logo-forget runOnChange:true splitStatements:false stripComments:false
--comment: Orders to delete the file of a logo that nothing uses any more: no company, and no offer that was approved with it. Whoever calls
--comment: it has locked the company, so nobody starts to use the logo at the same time.
set local role app_owner;

create or replace function crm.logo_forget(p_file_key uuid) returns void
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
begin
    if p_file_key is not null
        and not exists (select from crm.company_logos as l where l.file_key = p_file_key)
        and not exists (select from crm.offer_documents as d where d.logo_key = p_file_key)
    then
        perform jobs.task_enqueue('company_logo_delete', p_file_key);
    end if;
end
$$;

reset role;
