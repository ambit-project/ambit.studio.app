--liquibase formatted sql

--changeset studio:view-billing-app-vat-rates runOnChange:true splitStatements:false stripComments:false
--comment: Rates to choose from.
set local role billing_owner;

create or replace view billing_app.vat_rates as
select r.code, r.name, r.rate, r.position
from billing.vat_rates as r;

reset role;
