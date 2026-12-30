--liquibase formatted sql

--changeset studio:view-billing-app-invoice-vat runOnChange:true splitStatements:false stripComments:false
--comment: The table of VAT under the lines.
set local role billing_owner;

create or replace view billing_app.invoice_vat as
select v.invoice_id, v.vat_code, r.name as vat_name, r.position, v.net, v.vat, v.net + v.vat as gross
from billing.invoice_vat as v
join billing.vat_rates as r on r.code = v.vat_code;

reset role;
