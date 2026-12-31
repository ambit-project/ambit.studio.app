--liquibase formatted sql

--changeset studio:view-crm-app-offers runOnChange:true splitStatements:false stripComments:false
--comment: Offers of the leads that the person may see. One that is out of date can still be won when it was sent. A mail that has gone
--comment: makes an offer sent also before its own status says so.
set local role app_owner;

create or replace view crm_app.offers as
select o.id, o.number, o.lead_id, l.title as lead_title, l.stage as lead_stage, l.company_id, c.name as company_name, l.owner_id,
       p.name as owner_name, o.currency_code, o.net, o.valid_until,
       (case when o.status = 'approved' and m.sent_at is null and m.id is not null and w.error is null then 'sending'
             when o.status in ('approved', 'sent') and o.valid_until < crm.today() then 'expired'
             when o.status = 'approved' and m.sent_at is not null then 'sent'
             else o.status end)::varchar(20) as status,
       o.lost_reason, coalesce(o.sent_at, m.sent_at) as sent_at, o.created_at, o.xmin::text::bigint as row_version,
       (case when d.id is null then null when d.drawn_at is not null then 'ready' when e.error is not null then 'failed'
             else 'preparing' end)::varchar(20) as pdf_status,
       e.error as pdf_error, m.recipient as mail_recipient, w.error as mail_error
from crm.offers as o
join crm.leads as l on l.id = o.lead_id
join crm.companies as c on c.id = l.company_id
left join auth_internal.people as p on p.id = l.owner_id
left join crm.offer_documents as d on d.offer_id = o.id
-- Asked only about a document that is not ready.
left join lateral (select jobs.task_error('offer_pdf', d.id) as error where d.drawn_at is null and d.id is not null) as e on true
-- The last one. There is another only after the worker has given up the earlier.
left join lateral (
    select i.id, i.recipient, i.sent_at from crm.offer_mails as i where i.document_id = d.id order by i.id desc limit 1
) as m on true
left join lateral (select jobs.task_error('offer_mail', m.id) as error where m.sent_at is null and m.id is not null) as w on true;
comment on column crm_app.offers.number is '@search';
comment on column crm_app.offers.company_name is '@search';
comment on view crm_app.offers is '@tool Offers of the leads that the person may see. status is draft, approved, sending, sent, expired,
    won or lost. net is without VAT. Do not add values in different currencies.';

reset role;
