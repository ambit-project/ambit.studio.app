--liquibase formatted sql

--changeset studio:view-crm-app-companies runOnChange:true splitStatements:false stripComments:false
--comment: All companies. ?q= looks into the name and the tax number.
set local role app_owner;

create or replace view crm_app.companies as
select c.id, c.name, c.tax_id, c.phone, c.email, c.address, c.client_since, c.created_at,
       c.country_code, n.name as country_name, c.industry_code, i.name as industry_name, c.size_code, s.name as size_name,
       c.xmin::text::bigint as row_version, g.file_key as logo_key,
       c.responsible_id, p.name as responsible_name, c.responsible_id is not null as has_responsible,
       c.website
from crm.companies as c
join crm.countries as n on n.code = c.country_code
left join crm.industries as i on i.code = c.industry_code
left join crm.company_sizes as s on s.code = c.size_code
left join crm.company_logos as g on g.company_id = c.id
left join auth_internal.people as p on p.id = c.responsible_id;
comment on column crm_app.companies.name is '@search';
comment on column crm_app.companies.tax_id is '@search';
comment on view crm_app.companies is '@tool All companies, clients or not. clientSince is empty until the first lead is won. The responsible
    person looks after the company.';

reset role;
