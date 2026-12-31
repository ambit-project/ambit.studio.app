--liquibase formatted sql

--changeset studio:procedure-crm-app-offer-line-add runOnChange:true splitStatements:false stripComments:false
--comment: At the end of a draft. The version is the one of the offer.
set local role app_owner;

create or replace procedure crm_app.offer_line_add(
    p_offer_id uuid, p_description text, p_quantity numeric, p_unit_price numeric, inout p_row_version bigint, out p_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('leads.manage');
    v_description text := crm.clean_text(p_description, 'description', 500, 'Enter what it is for.');
begin
    perform crm.open_offer_lock(p_offer_id, p_row_version, 'draft');
    perform crm.check_offer_line(p_quantity, p_unit_price);

    p_id := uuidv7();
    insert into crm.offer_lines (id, offer_id, position, description, quantity, unit_price)
    select p_id, p_offer_id, coalesce(max(l.position), 0) + 1, v_description, p_quantity, p_unit_price
    from crm.offer_lines as l
    where l.offer_id = p_offer_id;
    p_row_version := crm.offer_recalculate(p_offer_id);
end
$$;
comment on procedure crm_app.offer_line_add is 'Adds a line at the end of a draft. unitPrice is without VAT, in the currency of
    the offer. rowVersion is the one of the offer, and it is new after each change of a line.';

reset role;
