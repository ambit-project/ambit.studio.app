--liquibase formatted sql

--changeset studio:procedure-crm-app-note-create runOnChange:true splitStatements:false stripComments:false
--comment: A note about a company.
set local role app_owner;

create or replace procedure crm_app.note_create(p_company_id uuid, p_body text, out p_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('companies.manage');
    v_body text := crm.clean_text(p_body, 'body', 4000, 'Write something first.');
begin
    if not exists (select 1 from crm.companies as c where c.id = p_company_id) then
        raise exception 'This company does not exist.' using errcode = 'U1026', column = 'company_id';
    end if;

    insert into crm.notes (company_id, body, author_id)
    values (p_company_id, v_body, v_actor_id)
    returning id into p_id;
end
$$;
comment on procedure crm_app.note_create is '@tool Adds a note about a company, signed by the person on whose behalf you work. Sent
    twice, it is there twice.';

reset role;
