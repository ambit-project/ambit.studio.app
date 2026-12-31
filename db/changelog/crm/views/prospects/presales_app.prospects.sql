--liquibase formatted sql

--changeset studio:view-presales-app-prospects runOnChange:true splitStatements:false stripComments:false
--comment: All prospects, for everybody who may enter. ?q= looks into the name and the tax number.
set local role app_owner;

create or replace view presales_app.prospects as
select p.id, p.name, p.tax_id, p.website, p.temperature, p.note, p.status, p.status in ('new', 'taken') as is_open,
       p.taker_id, t.name as taker_name, p.company_id, p.rejected_reason, p.created_at, p.created_by, a.name as created_by_name,
       p.xmin::text::bigint as row_version
from crm.prospects as p
left join auth_internal.people as t on t.id = p.taker_id
left join auth_internal.people as a on a.id = p.created_by;
comment on column presales_app.prospects.name is '@search';
comment on column presales_app.prospects.tax_id is '@search';
comment on column presales_app.prospects.is_open is 'New or taken, so there is still something to do.';
comment on view presales_app.prospects is '@tool Companies found by pre-sales, before they are in the CRM. temperature is hot or cold.
    status is new, taken, converted or rejected. isOpen is true for new and taken ones.';

reset role;
