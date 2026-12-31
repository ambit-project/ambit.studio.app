--liquibase formatted sql

--changeset studio:procedure-presales-app-prospect-update runOnChange:true splitStatements:false stripComments:false
--comment: All fields together, as on the form. Until somebody takes the prospect, its author corrects it.
set local role app_owner;

create or replace procedure presales_app.prospect_update(
    p_id uuid, p_name text, p_temperature text, inout p_row_version bigint, p_tax_id text default null,
    p_website text default null, p_note text default null)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('prospects.view');
    v_name text := crm.clean_text(p_name, 'name', 200, 'Enter the name of the company.');
    v_tax_id text := crm.clean_tax_id(p_tax_id, 'PL');
    v_website text := crm.clean_website(p_website);
    v_note text := crm.clean_text(p_note, 'note', 1000);
    v_prospect crm.prospects := crm.prospect_lock(p_id, p_row_version, 'new', 'taken');
begin
    if v_actor_id is distinct from coalesce(v_prospect.taker_id, v_prospect.created_by) then
        raise exception '%', case v_prospect.status
            when 'new' then 'Only the person who added this prospect can change it before somebody takes it.'
            else 'Only the person who has taken this prospect can change it.'
        end using errcode = 'U1304';
    end if;
    perform crm.check_temperature(p_temperature);
    if v_tax_id is distinct from v_prospect.tax_id then
        perform crm.check_prospect_tax_id(v_tax_id, p_id);
    end if;
    if (v_prospect.name, v_prospect.tax_id, v_prospect.website, v_prospect.temperature, v_prospect.note)
        is not distinct from (v_name, v_tax_id, v_website, p_temperature, v_note) then
        return;
    end if;
    update crm.prospects
    set name = v_name, tax_id = v_tax_id, website = v_website, temperature = p_temperature, note = v_note
    where id = p_id;
    select p.xmin::text::bigint into p_row_version from crm.prospects as p where p.id = p_id;
end
$$;
comment on procedure presales_app.prospect_update is 'Changes a prospect that is new or taken. Send all the fields, because an
    optional one that is left out becomes empty. While it is new, only the person who added it may do it, and later only the one
    who has taken it.';

reset role;
