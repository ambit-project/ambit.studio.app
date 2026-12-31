--liquibase formatted sql

--changeset studio:view-billing-app-waiting-clients runOnChange:true splitStatements:false stripComments:false
--comment: For whom an invoice can be made: one row for each client and currency.
set local role app_owner;

create or replace view billing_app.waiting_clients as
select h.client_id, c.name as client_name, h.currency_code, count(*) as charges_count, sum(h.net_price) as net,
       min(h.charged_at) as oldest_charged_at
from billing.waiting_charges() as h
join billing.clients as c on c.id = h.client_id
group by h.client_id, c.name, h.currency_code;
comment on view billing_app.waiting_clients is 'For whom an invoice can be made now: one row for each client and currency, with
    what is on no invoice and was not skipped. net is without VAT.';

reset role;
