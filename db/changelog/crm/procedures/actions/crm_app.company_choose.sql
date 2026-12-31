--liquibase formatted sql

--changeset studio:procedure-crm-app-company-choose runOnChange:true splitStatements:false stripComments:false
--comment: Remembers that the person has just chosen this company to work with.
set local role app_owner;

create or replace procedure crm_app.company_choose(p_company_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('leads.manage');
begin
    if crm.company_of(p_company_id, null) is null then
        raise exception 'Choose a company.' using errcode = 'U1001', column = 'company_id';
    end if;
    perform crm.company_remember(v_actor_id, p_company_id);
end
$$;
comment on procedure crm_app.company_choose is 'Puts a company first on the list of recent ones of the person who sends it.
    Nothing changes for others.';

reset role;
