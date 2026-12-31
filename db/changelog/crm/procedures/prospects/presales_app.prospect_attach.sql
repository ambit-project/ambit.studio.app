--liquibase formatted sql

--changeset studio:procedure-presales-app-prospect-attach runOnChange:true splitStatements:false stripComments:false
--comment: The company was already in the CRM. It stays as it is, and the prospect points at it.
set local role app_owner;

create or replace procedure presales_app.prospect_attach(p_id uuid, p_company_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('prospects.take');
    v_prospect crm.prospects := crm.prospect_lock(p_id, p_row_version, 'taken');
begin
    perform crm.check_taker(v_prospect);
    if not exists (select 1 from crm.companies as c where c.id = p_company_id) then
        raise exception 'This company does not exist.' using errcode = 'U1403', column = 'company_id';
    end if;
    p_row_version := crm.prospect_move(p_id, 'converted', p_taker_id => v_prospect.taker_id, p_company_id => p_company_id);
end
$$;
comment on procedure presales_app.prospect_attach is 'Closes a taken prospect when its company is already in the CRM. The company
    stays as it is, and the prospect points at it. Only the person who has taken the prospect, or a manager, may do it.';

reset role;
