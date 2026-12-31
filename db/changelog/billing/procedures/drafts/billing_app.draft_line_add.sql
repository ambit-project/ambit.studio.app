--liquibase formatted sql

--changeset studio:procedure-billing-app-draft-line-add runOnChange:true splitStatements:false stripComments:false
--comment: A line that does not come from a charge, e.g. a discount agreed by telephone.
set local role app_owner;

create or replace procedure billing_app.draft_line_add(
    p_invoice_id uuid, p_description text, p_quantity numeric, p_unit_price numeric, p_vat_code text, inout p_row_version bigint,
    out p_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('billing.manage');
    v_description text := billing.clean_text(p_description, 'description', 500, 'Enter what it is for.');
    v_draft billing.invoices := billing.draft_lock(p_invoice_id, p_row_version);
begin
    if v_draft.kind = 'correction' then
        raise exception 'A correction has the lines of its invoice. Change their quantity or price.' using errcode = 'U1933';
    end if;
    perform billing.check_line(p_quantity, p_unit_price, p_vat_code);

    insert into billing.invoice_lines (invoice_id, position, description, quantity, unit_price, vat_code, net)
    select p_invoice_id, coalesce(max(l.position), 0) + 1, v_description, p_quantity, p_unit_price, p_vat_code,
           round(p_quantity * p_unit_price, 2)
    from billing.invoice_lines as l
    where l.invoice_id = p_invoice_id
    returning id into p_id;
    p_row_version := billing.draft_recalculate(p_invoice_id);
end
$$;
comment on procedure billing_app.draft_line_add is 'Adds a line that does not come from a charge at the end of a draft. unitPrice
    is without VAT. A correction cannot get new lines. rowVersion is the one of the invoice, and it is new after each change of a
    line.';

reset role;
