--liquibase formatted sql

--changeset studio:view-billing-app-vat-rates runOnChange:true splitStatements:false stripComments:false
--comment: Rates to choose from.
set local role app_owner;

create or replace view billing_app.vat_rates as
select r.code, r.name, r.rate, r.position
from billing.vat_rates as r;
comment on view billing_app.vat_rates is 'Rates of VAT to choose from for a line of an invoice. code is what the other operations
    take as vatCode. Sort by position.';

reset role;
