--liquibase formatted sql

--changeset studio:view-billing-app-clients runOnChange:true splitStatements:false stripComments:false
--comment: Clients as they will be on an invoice, with their time to pay.
set local role app_owner;

create or replace view billing_app.clients as
select c.id, c.name, c.tax_id, c.address, c.country_code, c.email, c.is_active, billing.payment_days(c.id) as payment_days
from billing.clients as c;
comment on column billing_app.clients.name is '@search';
comment on column billing_app.clients.tax_id is '@search';
comment on view billing_app.clients is 'Clients with the data that a new invoice will have. It comes from the CRM and is changed
    there. paymentDays is how long the client has to pay, 14 when nobody has set it.';

reset role;
