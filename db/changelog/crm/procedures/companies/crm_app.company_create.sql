--liquibase formatted sql

--changeset studio:procedure-crm-app-company-create runOnChange:true splitStatements:false stripComments:false
--comment: A new company, not a client yet.
set local role app_owner;

-- The earlier ones, without the responsible person and the website, would stay next to this one.
drop procedure if exists crm_app.company_create(text, out uuid, text, text, text, text, text, text, text);
drop procedure if exists crm_app.company_create(text, out uuid, text, text, text, text, text, text, text, uuid);

create or replace procedure crm_app.company_create(
    p_name text, out p_id uuid, p_tax_id text default null, p_phone text default null,
    p_email text default null, p_address text default null, p_country_code text default 'PL',
    p_industry_code text default null, p_size_code text default null,
    p_responsible_id uuid default null, p_website text default null)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('companies.manage');
    v_name text := crm.clean_text(p_name, 'name', 200, 'Enter the name of the company.');
    v_tax_id text := crm.clean_tax_id(p_tax_id, p_country_code);
    v_phone text := crm.clean_text(p_phone, 'phone', 50);
    v_email text := crm.clean_email(p_email);
    v_address text := crm.clean_text(p_address, 'address', 300);
    v_website text := crm.clean_website(p_website);
begin
    perform crm.check_company_codes(p_country_code, p_industry_code, p_size_code);
    if exists (select 1 from crm.companies as c where c.tax_id = v_tax_id and c.country_code = p_country_code) then
        raise exception 'A company with this tax number already exists.' using errcode = 'U1902', column = 'tax_id';
    end if;

    -- Nobody is also an answer, so an empty one does not mean the person who adds the company.
    if p_responsible_id is not null then
        perform crm.check_sales_person(p_responsible_id, 'responsible_id');
    end if;

    insert into crm.companies (name, tax_id, phone, email, address, country_code, industry_code, size_code, responsible_id,
                               website, created_by)
    values (v_name, v_tax_id, v_phone, v_email, v_address, p_country_code, p_industry_code, p_size_code,
            p_responsible_id, v_website, v_actor_id)
    returning id into p_id;
end
$$;
comment on procedure crm_app.company_create is 'Adds a company that is not a client yet. A Polish tax number is checked, and the
    same one cannot be used twice in one country. The codes come from countries, industries and company-sizes. Without
    responsibleId nobody looks after the company, and only a manager can choose somebody other than themselves.';

reset role;
