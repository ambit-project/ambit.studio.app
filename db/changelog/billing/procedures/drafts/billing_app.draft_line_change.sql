--liquibase formatted sql

--changeset studio:procedure-billing-app-draft-line-change runOnChange:true splitStatements:false stripComments:false
--comment: All fields together, as on the form. In a correction only the quantity and the price can be different. The version is the
--comment: one of the invoice.
set local role app_owner;

create or replace procedure billing_app.draft_line_change(
    p_id uuid, p_description text, p_quantity numeric, p_unit_price numeric, p_vat_code text, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('billing.manage');
    v_description text := billing.clean_text(p_description, 'description', 500, 'Enter what it is for.');
    v_draft billing.invoices := billing.draft_lock(billing.line_invoice(p_id), p_row_version);
    v_line billing.invoice_lines;
begin
    select l.* into v_line from billing.invoice_lines as l where l.id = p_id;
    perform billing.check_line(p_quantity, p_unit_price, p_vat_code);
    if v_draft.kind = 'correction' and (v_line.description, v_line.vat_code) is distinct from (v_description, p_vat_code) then
        raise exception 'A correction has the lines of its invoice. Change their quantity or price.' using errcode = 'U1933';
    end if;

    update billing.invoice_lines
    set description = v_description, quantity = p_quantity, unit_price = p_unit_price, vat_code = p_vat_code,
        net = round(p_quantity * p_unit_price, 2) - billing.line_net_before(v_line.corrected_line_id)
    where id = p_id;
    p_row_version := billing.draft_recalculate(v_draft.id);
end
$$;
comment on procedure billing_app.draft_line_change is 'Changes a line of a draft. Send all the fields. In a correction only the
    quantity and the price can be different, and they are the right ones, not the difference. id is the one of the line, and
    rowVersion the one of the invoice. It is new after each change of a line.';

reset role;
