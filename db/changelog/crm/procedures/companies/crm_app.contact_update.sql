--liquibase formatted sql

--changeset studio:procedure-crm-app-contact-update runOnChange:true splitStatements:false stripComments:false
--comment: All fields together, as on the form.
set local role app_owner;

create or replace procedure crm_app.contact_update(
    p_id uuid, p_name text, inout p_row_version bigint, p_position text default null, p_phone text default null, p_email text default null)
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
    v_contact crm.contacts := crm.contact_lock(p_id, p_row_version);
begin
    if (v_contact.name, v_contact.position, v_contact.phone, v_contact.email)
        is not distinct from (v_name, v_position, v_phone, v_email) then
        return;
    end if;

    update crm.contacts set name = v_name, position = v_position, phone = v_phone, email = v_email where id = p_id;

    select c.xmin::text::bigint into p_row_version from crm.contacts as c where c.id = p_id;
end
$$;
comment on procedure crm_app.contact_update is 'Changes the data of a contact. Send all the fields, because an optional one that
    is left out becomes empty. The company cannot be changed.';

reset role;
