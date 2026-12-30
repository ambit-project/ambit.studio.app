--liquibase formatted sql

--changeset studio:function-billing-draft-recalculate runOnChange:true splitStatements:false stripComments:false
--comment: Sums of a draft after a change of its lines. Returns the new version.
--comment: VAT of a correction is VAT of everything after it minus VAT of everything before it. Counting it from the difference alone
--comment: could leave one cent that nobody can ever pay.
set local role billing_owner;

create or replace function billing.draft_recalculate(p_id uuid) returns bigint
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_row_version bigint;
begin
    delete from billing.invoice_vat as v where v.invoice_id = p_id;
    insert into billing.invoice_vat (invoice_id, vat_code, net, vat)
    select p_id, present.vat_code, present.net, round((before.net + present.net) * r.rate, 2) - before.vat
    from (
        select l.vat_code, sum(l.net) as net from billing.invoice_lines as l where l.invoice_id = p_id group by l.vat_code
    ) as present
    join billing.vat_rates as r on r.code = present.vat_code
    cross join lateral (
        select coalesce(sum(v.net), 0) as net, coalesce(sum(v.vat), 0) as vat
        from billing.invoices as draft
        join billing.invoices as i on draft.corrected_invoice_id in (i.id, i.corrected_invoice_id) and i.number is not null
        join billing.invoice_vat as v on v.invoice_id = i.id and v.vat_code = present.vat_code
        where draft.id = p_id
    ) as before;

    -- Also when the sums are the same: a new version tells others that the lines are different.
    update billing.invoices as i
    set net = sums.net, vat = sums.vat
    from (
        select coalesce(sum(v.net), 0) as net, coalesce(sum(v.vat), 0) as vat from billing.invoice_vat as v where v.invoice_id = p_id
    ) as sums
    where i.id = p_id;

    select t.xmin::text::bigint into v_row_version from billing.invoices as t where t.id = p_id;
    return v_row_version;
end
$$;

reset role;
