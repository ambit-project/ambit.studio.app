--liquibase formatted sql

--changeset studio:procedure-crm-app-lead-create runOnChange:true splitStatements:false stripComments:false
--comment: A new lead. Its owner is the person who adds it, unless a manager gives it to somebody.
set local role app_owner;

create or replace procedure crm_app.lead_create(
    p_company_id uuid, p_title text, p_estimated_value numeric, out p_id uuid,
    p_currency_code text default 'PLN', p_owner_id uuid default null)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('leads.manage');
    v_title text := crm.clean_text(p_title, 'title', 200, 'Enter a title.');
    v_owner_id uuid := coalesce(p_owner_id, v_actor_id);
begin
    perform crm.check_lead_value(p_estimated_value, p_currency_code);
    perform crm.check_sales_person(v_owner_id, 'owner_id');
    if not exists (select 1 from crm.companies as c where c.id = p_company_id) then
        raise exception 'This company does not exist.' using errcode = 'U1026', column = 'company_id';
    end if;

    -- Not from RETURNING, which on a table with row-level security also asks whether the new row is visible.
    p_id := uuidv7();
    insert into crm.leads (id, company_id, title, owner_id, estimated_value, currency_code)
    values (p_id, p_company_id, v_title, v_owner_id, p_estimated_value, p_currency_code);
    insert into crm.lead_stage_history (lead_id, to_stage, actor_id) values (p_id, 'new', v_actor_id);
end
$$;
comment on procedure crm_app.lead_create is 'Adds a lead (a chance to sell) in the stage new, for a company that is already in the
    CRM. estimatedValue is without VAT, in PLN, EUR or USD. Without ownerId it belongs to the person who sends it, and only a
    manager can give it to somebody else.';

reset role;
