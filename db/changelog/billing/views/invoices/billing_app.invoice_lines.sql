--liquibase formatted sql

--changeset studio:view-billing-app-invoice-lines runOnChange:true splitStatements:false stripComments:false
--comment: Lines of invoices. In a correction the quantity and the price are the right ones, and net is the difference.
set local role app_owner;

create or replace view billing_app.invoice_lines as
select l.id, l.invoice_id, l.position, l.description, l.quantity, l.unit_price, l.vat_code, l.net, l.charge_id, l.corrected_line_id
from billing.invoice_lines as l;
comment on view billing_app.invoice_lines is 'Lines of invoices, corrections and drafts. Filter by invoiceId and sort by position.
    In a correction, quantity and unitPrice are the right ones, and net is only the difference. chargeId is empty for a line that
    somebody has added by hand.';

reset role;
