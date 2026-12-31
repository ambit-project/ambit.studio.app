--liquibase formatted sql

--changeset studio:view-crm-app-clients runOnChange:true splitStatements:false stripComments:false
--comment: Companies that have bought something.
set local role app_owner;

create or replace view crm_app.clients as
select c.id, c.name, c.tax_id, c.country_code, c.client_since
from crm.companies as c
where c.client_since is not null;
comment on column crm_app.clients.name is '@search';
comment on column crm_app.clients.tax_id is '@search';
comment on view crm_app.clients is 'Companies that have bought something, so at least one of their leads was won. clientSince is
    the moment of the first win, and it stays when that lead is opened again.';

reset role;
