--liquibase formatted sql

--changeset studio:procedure-billing-app-draft-line-remove runOnChange:true splitStatements:false stripComments:false
--comment: A charge from this line waits for an invoice again.
set local role app_owner;

create or replace procedure billing_app.draft_line_remove(p_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('billing.manage');
    v_draft billing.invoices := billing.draft_lock(billing.line_invoice(p_id), p_row_version);
begin
    if v_draft.kind = 'correction' then
        raise exception 'A correction has the lines of its invoice. Change their quantity or price.' using errcode = 'U1933';
    end if;
    delete from billing.invoice_lines where id = p_id;
    p_row_version := billing.draft_recalculate(v_draft.id);
end
$$;
comment on procedure billing_app.draft_line_remove is 'Removes a line from a draft of an invoice. A charge from this line waits
    for an invoice again. Lines of a correction cannot be removed: set the quantity to zero instead. id is the one of the line,
    and rowVersion the one of the invoice.';

reset role;
