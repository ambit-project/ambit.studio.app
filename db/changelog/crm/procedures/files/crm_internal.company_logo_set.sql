--liquibase formatted sql

--changeset studio:procedure-crm-internal-company-logo-set runOnChange:true splitStatements:false stripComments:false
--comment: The service has already saved the file. Not in the API, because a browser must not choose the key of a file.
set local role app_owner;

create or replace procedure crm_internal.company_logo_set(p_company_id uuid, p_file_key uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('companies.manage');
begin
    perform crm.logo_change(p_company_id, p_file_key, v_actor_id);
end
$$;

grant execute on procedure crm_internal.company_logo_set to app;

reset role;
