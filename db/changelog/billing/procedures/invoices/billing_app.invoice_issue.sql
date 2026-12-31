--liquibase formatted sql

--changeset studio:procedure-billing-app-invoice-issue runOnChange:true splitStatements:false stripComments:false
--comment: Gives the number and writes down who sells and who buys. After this nothing changes. All of it is one transaction, so a failure
--comment: gives the number back.
set local role app_owner;

create or replace procedure billing_app.invoice_issue(
    p_id uuid, inout p_row_version bigint, out p_number text, p_issued_on date default null)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('billing.manage');
    v_draft billing.invoices := billing.draft_lock(p_id, p_row_version);
    v_issued_on date := coalesce(p_issued_on, billing.today());
    v_first billing.invoices;
begin
    if not exists (select from billing.invoice_lines as l where l.invoice_id = p_id) then
        raise exception 'Add a line first.' using errcode = 'U1934';
    end if;
    if v_draft.kind = 'invoice' and v_draft.gross <= 0 then
        raise exception 'There is nothing to pay for on this invoice.' using errcode = 'U1935';
    end if;
    if v_draft.kind = 'correction'
        and not exists (select from billing.invoice_lines as l where l.invoice_id = p_id and l.net <> 0) then
        raise exception 'Nothing is different yet. Change a quantity or a price.' using errcode = 'U1936';
    end if;
    if not exists (select from billing.sellers) then
        raise exception 'Enter the data of your company first.' using errcode = 'U1937';
    end if;
    if v_issued_on > billing.today() then
        raise exception 'An invoice cannot be issued in the future.' using errcode = 'U1074', column = 'issued_on';
    end if;
    if v_draft.kind = 'correction' then
        select i.* into v_first from billing.invoices as i where i.id = v_draft.corrected_invoice_id;
        if v_issued_on < v_first.issued_on then
            raise exception 'A correction cannot be earlier than its invoice.' using errcode = 'U1932', column = 'issued_on';
        end if;
    end if;

    p_number := billing.next_invoice_number(case v_draft.kind when 'invoice' then 'FV' else 'KOR' end, v_issued_on);
    update billing.invoices as i
    set number = p_number, issued_on = v_issued_on, issued_by = v_actor_id,
        due_on = case when i.kind = 'invoice' then v_issued_on + billing.payment_days(i.client_id) end,
        -- A correction is for the same buyer as its invoice, whatever is in the CRM now.
        buyer_name = coalesce(v_first.buyer_name, c.name),
        buyer_tax_id = case when v_first.id is null then c.tax_id else v_first.buyer_tax_id end,
        buyer_address = case when v_first.id is null then c.address else v_first.buyer_address end,
        buyer_country_code = coalesce(v_first.buyer_country_code, c.country_code),
        seller_name = s.name, seller_tax_id = s.tax_id, seller_address = s.address, seller_bank_account = s.bank_account
    from billing.clients as c, billing.sellers as s
    where i.id = p_id and c.id = i.client_id;

    select t.xmin::text::bigint into p_row_version from billing.invoices as t where t.id = p_id;
end
$$;
comment on procedure billing_app.invoice_issue is 'Gives a draft of an invoice or of a correction its number and freezes it for
    good, together with the data of the seller and the buyer. Later it can only be corrected. issuedOn is today when it is left
    out. It cannot be in the future or earlier than the last one issued, counted apart for invoices and corrections, and a
    correction cannot be earlier than its invoice. The day of payment comes from the paymentDays of the client.';

reset role;
