--liquibase formatted sql

--changeset studio:procedure-crm-app-offer-create runOnChange:true splitStatements:false stripComments:false
--comment: An empty draft for an open lead, in the currency of the lead.
set local role app_owner;

create or replace procedure crm_app.offer_create(
    p_lead_id uuid, p_valid_until date, out p_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('leads.manage');
    v_lead crm.leads;
begin
    perform crm.check_valid_until(p_valid_until);
    select l.* into v_lead from crm.leads as l where l.id = p_lead_id for update;
    if not found then
        raise exception 'This lead does not exist.' using errcode = 'U1402';
    end if;
    if v_lead.closed_at is not null then
        raise exception 'This lead is closed. Open it again to change it.' using errcode = 'U1911';
    end if;

    -- Not from RETURNING, which on a table with row-level security also asks whether the new row is visible.
    p_id := uuidv7();
    insert into crm.offers (id, lead_id, number, currency_code, valid_until, created_by)
    values (p_id, p_lead_id, crm.next_offer_number(), v_lead.currency_code, p_valid_until, v_actor_id);
end
$$;
comment on procedure crm_app.offer_create is 'Adds an empty draft of an offer for an open lead, with the next number and in the
    currency of the lead. validUntil is from today to a year from now. Then add the lines.';

reset role;
