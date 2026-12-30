--liquibase formatted sql

--changeset studio:view-billing-app-charges runOnChange:true splitStatements:false stripComments:false
--comment: What clients have to pay for.
set local role billing_owner;

create or replace view billing_app.charges as
select h.id, h.client_id, c.name as client_name, h.service_id, h.project_code, h.name, h.domain_name, h.net_price, h.currency_code,
       lower(h.period) as period_from, upper(h.period) as period_to, h.charged_at
from billing.charges as h
join billing.clients as c on c.id = h.client_id;

reset role;
