--liquibase formatted sql

--changeset studio:procedure-crm-app-note-delete runOnChange:true splitStatements:false stripComments:false
--comment: Only the author can take a note back, or a sales manager.
set local role app_owner;

create or replace procedure crm_app.note_delete(p_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('companies.manage');
    v_author_id uuid;
begin
    select n.author_id into v_author_id from crm.notes as n where n.id = p_id for update;
    if not found then
        raise exception 'This note does not exist.' using errcode = 'U1406';
    end if;
    if v_author_id <> v_actor_id and not auth_internal.has_permission('leads.all') then
        raise exception 'You can delete only your own notes.' using errcode = 'U1302';
    end if;
    delete from crm.notes where id = p_id;
end
$$;
comment on procedure crm_app.note_delete is 'Deletes a note about a company for good. Only its author or a manager may do it.';

reset role;
