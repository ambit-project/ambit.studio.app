--liquibase formatted sql

--changeset studio:view-billing-app-charges runOnChange:true splitStatements:false stripComments:false
--comment: What clients have to pay for, and what has happened to it: it waits, is on a draft or on an invoice, or was skipped.
set local role app_owner;

create or replace view billing_app.charges as
select h.id, h.client_id, c.name as client_name, h.service_id, h.project_code, h.name, h.domain_name, h.net_price, h.currency_code,
       lower(h.period) as period_from, upper(h.period) as period_to, h.charged_at,
       (case when s.charge_id is not null then 'skipped'
             when i.id is null then 'waiting'
             when i.number is null then 'draft'
             else 'invoiced' end)::varchar(20) as status,
       i.id as invoice_id, i.number as invoice_number, s.reason as skip_reason
from billing.charges as h
join billing.clients as c on c.id = h.client_id
left join billing.skipped_charges as s on s.charge_id = h.id
left join billing.invoice_lines as l on l.charge_id = h.id
left join billing.invoices as i on i.id = l.invoice_id;
comment on view billing_app.charges is 'What clients have to pay for, as it comes from delivery. status is waiting, draft,
    invoiced or skipped. netPrice is without VAT. periodFrom and periodTo are empty for work that is paid for once, and periodTo
    is the first day after the period. Do not add values in different currencies.';

reset role;
