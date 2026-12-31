--liquibase formatted sql

--changeset studio:procedure-crm-app-company-update runOnChange:true splitStatements:false stripComments:false
--comment: All fields together, as on the form. What an invoice shows about a client also goes to the other
--comment: services.
set local role app_owner;

-- The earlier one, without the website, would stay next to this one.
drop procedure if exists crm_app.company_update(uuid, text, text, inout bigint, text, text, text, text, text, text);
create or replace procedure crm_app.company_update(
    p_id uuid, p_name text, p_country_code text, inout p_row_version bigint, p_tax_id text default null, p_phone text default null,
    p_email text default null, p_address text default null, p_industry_code text default null,
    p_size_code text default null, p_website text default null)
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
    v_company crm.companies := crm.company_lock(p_id, p_row_version);
    -- The phone, the website, the industry and the size stay in the CRM.
    v_is_other_client boolean := (v_company.name, v_company.tax_id, v_company.email, v_company.address, v_company.country_code)
        is distinct from (v_name, v_tax_id, v_email, v_address, p_country_code);
begin
    perform crm.check_company_codes(p_country_code, p_industry_code, p_size_code, v_company);
    if exists (select 1 from crm.companies as c where c.tax_id = v_tax_id and c.country_code = p_country_code and c.id <> p_id) then
        raise exception 'A company with this tax number already exists.' using errcode = 'U1902', column = 'tax_id';
    end if;
    if (v_company.name, v_company.tax_id, v_company.phone, v_company.email, v_company.address,
        v_company.country_code, v_company.industry_code, v_company.size_code, v_company.website)
        is not distinct from (v_name, v_tax_id, v_phone, v_email, v_address, p_country_code, p_industry_code, p_size_code, v_website) then
        return;
    end if;

    update crm.companies
    set name = v_name, tax_id = v_tax_id, phone = v_phone, email = v_email, address = v_address,
        country_code = p_country_code, industry_code = p_industry_code, size_code = p_size_code, website = v_website,
        client_version = client_version + case when client_since is not null and v_is_other_client then 1 else 0 end
    where id = p_id;
    if v_company.client_since is not null and v_is_other_client then
        perform crm.client_changed(p_id);
    end if;

    select c.xmin::text::bigint into p_row_version from crm.companies as c where c.id = p_id;
end
$$;
comment on procedure crm_app.company_update is 'Changes the data of a company. Send all the fields, because an optional one that
    is left out becomes empty. For a client, a new name, tax number, address, country or e-mail also goes to delivery and billing,
    but issued invoices stay as they were. Who is responsible is changed with company-assign.';

reset role;
