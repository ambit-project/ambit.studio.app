--liquibase formatted sql

--changeset studio:function-crm-company-of runOnChange:true splitStatements:false stripComments:false
--comment: The company that something is about: the one of the lead when there is a lead. Null when there is neither.
set local role app_owner;

create or replace function crm.company_of(p_company_id uuid, p_lead_id uuid) returns uuid
    language plpgsql
    stable
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_company_id uuid := p_company_id;
begin
    if p_lead_id is not null then
        select l.company_id into v_company_id from crm.leads as l where l.id = p_lead_id;
        if not found then
            raise exception 'This lead does not exist.' using errcode = 'U1034', column = 'lead_id';
        end if;
    elsif p_company_id is not null and not exists (select 1 from crm.companies as c where c.id = p_company_id) then
        raise exception 'This company does not exist.' using errcode = 'U1026', column = 'company_id';
    end if;
    return v_company_id;
end
$$;

reset role;
