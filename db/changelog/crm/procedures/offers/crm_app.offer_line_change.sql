--liquibase formatted sql

--changeset studio:procedure-crm-app-offer-line-change runOnChange:true splitStatements:false stripComments:false
--comment: All fields together, as on the form. The version is the one of the offer.
set local role app_owner;

create or replace procedure crm_app.offer_line_change(
    p_id uuid, p_description text, p_quantity numeric, p_unit_price numeric, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('leads.manage');
    v_description text := crm.clean_text(p_description, 'description', 500, 'Enter what it is for.');
    v_offer crm.offers := crm.open_offer_lock(crm.line_offer(p_id), p_row_version, 'draft');
begin
    perform crm.check_offer_line(p_quantity, p_unit_price);

    update crm.offer_lines
    set description = v_description, quantity = p_quantity, unit_price = p_unit_price
    where id = p_id;
    p_row_version := crm.offer_recalculate(v_offer.id);
end
$$;
comment on procedure crm_app.offer_line_change is 'Changes the text, the quantity and the price of a line in a draft. id is the
    one of the line, and rowVersion the one of the offer. It is new after each change of a line.';

reset role;
