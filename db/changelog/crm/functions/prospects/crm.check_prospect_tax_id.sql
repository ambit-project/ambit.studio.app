--liquibase formatted sql

--changeset studio:function-crm-check-prospect-tax-id runOnChange:true splitStatements:false stripComments:false
--comment: Refuses a company that is already in the CRM, or waits on the list. Says nothing more about it, because pre-sales does not see companies.
set local role app_owner;

create or replace function crm.check_prospect_tax_id(p_tax_id text, p_prospect_id uuid default null) returns void
    language plpgsql
    stable
    set search_path = pg_catalog, pg_temp
as $$
begin
    if exists (select 1 from crm.companies as c where c.tax_id = p_tax_id and c.country_code = 'PL') then
        raise exception 'This company is already in the CRM.' using errcode = 'U1902', column = 'tax_id';
    end if;
    if exists (
        select 1 from crm.prospects as p
        where p.tax_id = p_tax_id and p.status in ('new', 'taken') and p.id is distinct from p_prospect_id
    ) then
        raise exception 'This company is already on the list.' using errcode = 'U1902', column = 'tax_id';
    end if;
end
$$;

reset role;
