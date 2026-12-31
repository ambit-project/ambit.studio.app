--liquibase formatted sql

--changeset studio:procedure-presales-app-prospect-create runOnChange:true splitStatements:false stripComments:false
--comment: A company that somebody has found. It is not in the CRM until sales takes it and fills in the rest.
set local role app_owner;

create or replace procedure presales_app.prospect_create(
    p_name text, p_temperature text, out p_id uuid, p_tax_id text default null, p_website text default null,
    p_note text default null)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('prospects.add');
    v_name text := crm.clean_text(p_name, 'name', 200, 'Enter the name of the company.');
    v_tax_id text := crm.clean_tax_id(p_tax_id, 'PL');
    v_website text := crm.clean_website(p_website);
    v_note text := crm.clean_text(p_note, 'note', 1000);
begin
    perform crm.check_temperature(p_temperature);
    perform crm.check_prospect_tax_id(v_tax_id);
    insert into crm.prospects (name, tax_id, website, temperature, note, created_by)
    values (v_name, v_tax_id, v_website, p_temperature, v_note, v_actor_id)
    returning id into p_id;
end
$$;
comment on procedure presales_app.prospect_create is 'Adds a company that somebody has found, before it is in the CRM. temperature
    is hot or cold. taxId is a Polish NIP, and it is refused when the company is already in the CRM or waits on this list.';

reset role;
