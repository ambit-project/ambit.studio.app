--liquibase formatted sql

--changeset studio:procedure-crm-app-company-logo-remove runOnChange:true splitStatements:false stripComments:false
--comment: Offers that were approved with the logo keep it.
set local role app_owner;

create or replace procedure crm_app.company_logo_remove(p_company_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('companies.manage');
begin
    perform crm.logo_change(p_company_id, null, v_actor_id);
end
$$;
comment on procedure crm_app.company_logo_remove is 'Removes the logo of a company. Offers that were already approved with the
    logo keep it. When there is no logo, nothing happens.';

reset role;
