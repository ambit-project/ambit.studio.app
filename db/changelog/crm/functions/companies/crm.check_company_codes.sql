--liquibase formatted sql

--changeset studio:function-crm-check-company-codes runOnChange:true splitStatements:false stripComments:false
--comment: Codes from the dictionaries. One that is not active can only stay where it already is.
set local role app_owner;

create or replace function crm.check_company_codes(
    p_country_code text, p_industry_code text, p_size_code text, p_company crm.companies default null) returns void
    language plpgsql
    stable
    set search_path = pg_catalog, pg_temp
as $$
begin
    if not exists (
        select 1 from crm.countries as d
        where d.code = p_country_code and (d.is_active or d.code = p_company.country_code)
    ) then
        raise exception 'Choose a country from the list.' using errcode = 'U1063', column = 'country_code';
    end if;
    if p_industry_code is not null and not exists (
        select 1 from crm.industries as d
        where d.code = p_industry_code and (d.is_active or d.code = p_company.industry_code)
    ) then
        raise exception 'Choose an industry from the list.' using errcode = 'U1064', column = 'industry_code';
    end if;
    if p_size_code is not null and not exists (
        select 1 from crm.company_sizes as d
        where d.code = p_size_code and (d.is_active or d.code = p_company.size_code)
    ) then
        raise exception 'Choose a size from the list.' using errcode = 'U1065', column = 'size_code';
    end if;
end
$$;

reset role;
