--liquibase formatted sql

--changeset studio:view-crm-app-contacts runOnChange:true splitStatements:false stripComments:false
--comment: People in companies.
set local role app_owner;

create or replace view crm_app.contacts as
select k.id, k.company_id, k.name, k.position, k.phone, k.email, k.xmin::text::bigint as row_version
from crm.contacts as k;
comment on view crm_app.contacts is '@tool People who work in companies, with their phones and e-mails. Filter by companyId.';

reset role;
