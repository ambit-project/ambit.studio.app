--liquibase formatted sql

--changeset studio:view-delivery-app-project-services runOnChange:true splitStatements:false stripComments:false
--comment: What is delivered in projects.
set local role delivery_owner;

create or replace view delivery_app.project_services as
select s.id, s.project_id, s.kind, s.name, s.net_price, s.currency_code, s.billing, s.domain_name, s.renews_on, s.status,
       s.created_at, s.xmin::text::bigint as row_version
from delivery.project_services as s;

reset role;
