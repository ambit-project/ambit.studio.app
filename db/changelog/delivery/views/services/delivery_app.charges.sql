--liquibase formatted sql

--changeset studio:view-delivery-app-charges runOnChange:true splitStatements:false stripComments:false
--comment: What clients have to pay for.
set local role delivery_owner;

create or replace view delivery_app.charges as
select c.id, c.service_id, s.project_id, c.name, c.domain_name, c.net_price, c.currency_code,
       lower(c.period) as period_from, upper(c.period) as period_to, c.created_at
from delivery.charges as c
join delivery.project_services as s on s.id = c.service_id;

reset role;
