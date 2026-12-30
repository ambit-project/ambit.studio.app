--liquibase formatted sql

--changeset studio:view-crm-app-offers runOnChange:true splitStatements:false stripComments:false
--comment: Offers of the leads that the person may see. One that is out of date can still be won when it was sent.
set local role app_owner;

create or replace view crm_app.offers as
select o.id, o.number, o.lead_id, l.title as lead_title, l.stage as lead_stage, l.company_id, c.name as company_name, l.owner_id,
       p.name as owner_name, o.currency_code, o.net, o.valid_until,
       (case when o.status in ('approved', 'sent') and o.valid_until < crm.today() then 'expired' else o.status end)::varchar(20)
           as status,
       o.lost_reason, o.sent_at, o.created_at, o.xmin::text::bigint as row_version,
       (case when d.id is null then null when d.drawn_at is not null then 'ready' when e.error is not null then 'failed'
             else 'preparing' end)::varchar(20) as pdf_status,
       e.error as pdf_error
from crm.offers as o
join crm.leads as l on l.id = o.lead_id
join crm.companies as c on c.id = l.company_id
left join auth_internal.people as p on p.id = l.owner_id
left join crm.offer_documents as d on d.offer_id = o.id
-- Asked only about a document that is not ready.
left join lateral (select jobs.task_error('offer_pdf', d.id) as error where d.drawn_at is null and d.id is not null) as e on true;
comment on column crm_app.offers.number is '@search';
comment on column crm_app.offers.company_name is '@search';

reset role;
