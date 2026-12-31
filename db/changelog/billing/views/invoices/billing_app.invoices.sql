--liquibase formatted sql

--changeset studio:view-billing-app-invoices runOnChange:true splitStatements:false stripComments:false
--comment: Invoices, corrections and drafts, with what is paid today. Amounts of a correction are the difference.
set local role app_owner;

create or replace view billing_app.invoices as
select i.id, i.kind, i.number, i.client_id, coalesce(i.buyer_name, c.name) as client_name, i.currency_code, i.issued_on, i.due_on,
       i.net, i.vat, i.gross, b.gross as gross_after_corrections, b.paid, b.gross - b.paid as unpaid,
       (case when i.number is null then 'draft'
             when i.kind = 'correction' then 'issued'
             when b.gross <= b.paid then 'settled'
             when i.due_on < billing.today() then 'overdue'
             else 'issued' end)::varchar(20) as status,
       i.corrected_invoice_id, f.number as corrected_number, i.reason, i.created_at, i.xmin::text::bigint as row_version
from billing.invoices as i
join billing.clients as c on c.id = i.client_id
left join billing.invoices as f on f.id = i.corrected_invoice_id
left join billing.invoice_balances(billing.today()) as b on b.invoice_id = i.id;
comment on column billing_app.invoices.number is '@search';
comment on column billing_app.invoices.client_name is '@search';
comment on view billing_app.invoices is '@tool Invoices and corrections. status is draft, issued, overdue or settled. unpaid is what is
    still to be paid today. Amounts of a correction are only the difference. Do not add values in different currencies.';

reset role;
