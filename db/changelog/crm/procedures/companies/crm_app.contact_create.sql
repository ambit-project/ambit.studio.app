--liquibase formatted sql

--changeset studio:procedure-crm-app-contact-create runOnChange:true splitStatements:false stripComments:false
--comment: A new person in a company.
set local role app_owner;

create or replace procedure crm_app.contact_create(
    p_company_id uuid, p_name text, out p_id uuid, p_position text default null, p_phone text default null, p_email text default null)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('companies.manage');
    v_name text := crm.clean_text(p_name, 'name', 200, 'Enter a name.');
    v_position text := crm.clean_text(p_position, 'position', 100);
    v_phone text := crm.clean_text(p_phone, 'phone', 50);
    v_email text := crm.clean_email(p_email);
begin
    if not exists (select 1 from crm.companies as c where c.id = p_company_id) then
        raise exception 'This company does not exist.' using errcode = 'U1026', column = 'company_id';
    end if;

    insert into crm.contacts (company_id, name, position, phone, email)
    values (p_company_id, v_name, v_position, v_phone, v_email)
    returning id into p_id;
end
$$;
comment on procedure crm_app.contact_create is 'Adds a person who works in a company. Only the name is required.';

reset role;
