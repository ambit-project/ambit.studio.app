--liquibase formatted sql

--changeset studio:view-crm-app-countries runOnChange:true splitStatements:false stripComments:false
--comment: Countries to choose from. One that is not active stays at companies that have it.
set local role crm_owner;

create or replace view crm_app.countries as
select d.code, d.name, d.position, d.is_active
from crm.countries as d;

reset role;
