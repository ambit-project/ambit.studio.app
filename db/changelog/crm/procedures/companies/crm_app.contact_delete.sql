--liquibase formatted sql

--changeset studio:procedure-crm-app-contact-delete runOnChange:true splitStatements:false stripComments:false
--comment: Removes a person from a company. The history keeps who it was.
set local role app_owner;

create or replace procedure crm_app.contact_delete(p_id uuid, p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    perform auth_internal.require_permission('companies.manage');
    perform crm.contact_lock(p_id, p_row_version);
    delete from crm.contacts where id = p_id;
end
$$;
comment on procedure crm_app.contact_delete is 'Removes a contact from a company for good. Only the history of changes still shows
    who it was.';

reset role;
