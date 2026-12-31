--liquibase formatted sql

--changeset studio:procedure-billing-app-invoice-correct runOnChange:true splitStatements:false stripComments:false
--comment: A draft of a correction, with the lines as they are after the earlier corrections. Change what was wrong, then issue it.
set local role app_owner;

create or replace procedure billing_app.invoice_correct(p_invoice_id uuid, p_reason text, out p_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('billing.manage');
    v_reason text := billing.clean_text(p_reason, 'reason', 300, 'Enter why it is corrected.');
    v_first billing.invoices;
begin
    -- The lock lets only one person begin a correction of this invoice.
    select i.* into v_first from billing.invoices as i where i.id = p_invoice_id for update;
    if not found then
        raise exception 'This invoice does not exist.' using errcode = 'U1421';
    end if;
    if v_first.number is null or v_first.kind <> 'invoice' then
        raise exception 'Only an issued invoice can be corrected.' using errcode = 'U1938';
    end if;
    if exists (select from billing.invoices as i where i.corrected_invoice_id = p_invoice_id and i.number is null) then
        raise exception 'There is already a draft of a correction. Finish it or delete it.' using errcode = 'U1939';
    end if;

    insert into billing.invoices (kind, client_id, currency_code, corrected_invoice_id, reason, created_by)
    values ('correction', v_first.client_id, v_first.currency_code, p_invoice_id, v_reason, v_actor_id)
    returning id into p_id;
    insert into billing.invoice_lines (invoice_id, position, corrected_line_id, description, quantity, unit_price, vat_code, net)
    select p_id, l.position, l.id, l.description, latest.quantity, latest.unit_price, l.vat_code, 0
    from billing.invoice_lines as l
    cross join lateral (
        -- The line itself, or the last correction of it. Identifiers go with the time.
        select t.quantity, t.unit_price
        from billing.invoice_lines as t
        where l.id in (t.id, t.corrected_line_id) and t.invoice_id <> p_id
        order by t.id desc
        limit 1
    ) as latest
    where l.invoice_id = p_invoice_id;
    perform billing.draft_recalculate(p_id);
end
$$;
comment on procedure billing_app.invoice_correct is 'Makes a draft of a correction of an issued invoice, with the reason. Its
    lines are as they are after the earlier corrections, so change what was wrong and then issue it. One invoice can have only one
    such draft at a time. invoiceId is always the first invoice, not a correction.';

reset role;
