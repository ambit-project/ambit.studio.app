--liquibase formatted sql

--changeset studio:view-crm-app-companies runOnChange:true splitStatements:false stripComments:false
--comment: All companies. ?q= looks into the name and the tax number.
set local role crm_owner;

create or replace view crm_app.companies as
select c.id, c.name, c.tax_id, c.phone, c.email, c.address, c.client_since, c.created_at,
       c.xmin::text::bigint as row_version
from crm.companies as c;
comment on column crm_app.companies.name is '@search';
comment on column crm_app.companies.tax_id is '@search';

reset role;
