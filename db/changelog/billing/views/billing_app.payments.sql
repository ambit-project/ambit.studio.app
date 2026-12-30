--liquibase formatted sql

--changeset studio:view-billing-app-payments runOnChange:true splitStatements:false stripComments:false
--comment: Payments of clients, also the withdrawn ones.
set local role billing_owner;

create or replace view billing_app.payments as
select p.id, p.client_id, c.name as client_name, p.received_on, p.amount, p.currency_code, p.title, p.withdrawn_at, p.withdrawn_reason,
       a.name as created_by_name, p.created_at, p.xmin::text::bigint as row_version
from billing.payments as p
join billing.clients as c on c.id = p.client_id
left join auth_internal.people as a on a.id = p.created_by;

reset role;
