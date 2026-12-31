--liquibase formatted sql

--changeset studio:procedure-presales-app-prospect-convert runOnChange:true splitStatements:false stripComments:false
--comment: The prospect becomes a new company, with what the person has filled in. The one who has taken it is responsible for the company.
set local role app_owner;

create or replace procedure presales_app.prospect_convert(
    p_id uuid, p_name text, p_row_version bigint, out p_company_id uuid, p_tax_id text default null, p_phone text default null,
    p_email text default null, p_address text default null, p_country_code text default 'PL',
    p_industry_code text default null, p_size_code text default null, p_website text default null)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('prospects.take');
    v_prospect crm.prospects := crm.prospect_lock(p_id, p_row_version, 'taken');
begin
    perform crm.check_taker(v_prospect);
    -- The rules of a company are there. When it refuses, nothing is saved, because all of this is one transaction.
    call crm_app.company_create(
        p_name => p_name, p_id => p_company_id, p_tax_id => p_tax_id, p_phone => p_phone, p_email => p_email,
        p_address => p_address, p_country_code => p_country_code, p_industry_code => p_industry_code,
        p_size_code => p_size_code, p_responsible_id => v_prospect.taker_id, p_website => p_website);
    perform crm.prospect_move(p_id, 'converted', p_taker_id => v_prospect.taker_id, p_company_id => p_company_id);
end
$$;
comment on procedure presales_app.prospect_convert is 'Makes a new company in the CRM from a taken prospect, with the data that is
    sent and not with that of the prospect. Whoever has taken the prospect is responsible for the company. Only that person, or a
    manager, may do it. companyId in the answer is the new company.';

reset role;
