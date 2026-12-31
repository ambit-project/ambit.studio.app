--liquibase formatted sql

--changeset studio:procedure-crm-app-lead-update runOnChange:true splitStatements:false stripComments:false
--comment: The title and the value of an open lead. The stage and the owner have procedures of their own.
set local role app_owner;

create or replace procedure crm_app.lead_update(
    p_id uuid, p_title text, p_estimated_value numeric, p_currency_code text, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('leads.manage');
    v_title text := crm.clean_text(p_title, 'title', 200, 'Enter a title.');
    v_lead crm.leads := crm.open_lead_lock(p_id, p_row_version);
begin
    perform crm.check_lead_value(p_estimated_value, p_currency_code);
    if (v_lead.title, v_lead.estimated_value, v_lead.currency_code) = (v_title, p_estimated_value, p_currency_code) then
        return;
    end if;

    update crm.leads
    set title = v_title, estimated_value = p_estimated_value, currency_code = p_currency_code
    where id = p_id;

    select l.xmin::text::bigint into p_row_version from crm.leads as l where l.id = p_id;
end
$$;
comment on procedure crm_app.lead_update is 'Changes the title, the value and the currency of an open lead. The stage and the
    owner have operations of their own.';

reset role;
