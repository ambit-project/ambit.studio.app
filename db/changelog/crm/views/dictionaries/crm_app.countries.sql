--liquibase formatted sql

--changeset studio:view-crm-app-countries runOnChange:true splitStatements:false stripComments:false
--comment: Countries to choose from. One that is not active stays at companies that have it.
set local role app_owner;

create or replace view crm_app.countries as
select d.code, d.name, d.position, d.is_active
from crm.countries as d;
comment on view crm_app.countries is 'Countries to choose from, with codes of two letters such as PL. One with isActive false
    cannot be chosen any more, but companies that have it keep it. Sort by position.';

reset role;
