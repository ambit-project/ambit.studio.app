--liquibase formatted sql

--changeset studio:view-billing-app-payments runOnChange:true splitStatements:false stripComments:false
--comment: Payments of clients, also the withdrawn ones.
set local role app_owner;

create or replace view billing_app.payments as
select p.id, p.client_id, c.name as client_name, p.received_on, p.amount, p.currency_code, p.title, p.withdrawn_at, p.withdrawn_reason,
       a.name as created_by_name, p.created_at, p.xmin::text::bigint as row_version,
       (case when p.withdrawn_at is null then 'received' else 'withdrawn' end)::varchar(10) as status
from billing.payments as p
join billing.clients as c on c.id = p.client_id
left join auth_internal.people as a on a.id = p.created_by;
comment on column billing_app.payments.client_name is '@search';
comment on column billing_app.payments.title is '@search';
comment on view billing_app.payments is 'Payments from clients. status is received or withdrawn, and a withdrawn one covers no
    invoice. withdrawnReason says why. Do not add values in different currencies.';

reset role;
