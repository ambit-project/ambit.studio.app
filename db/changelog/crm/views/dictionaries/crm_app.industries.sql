--liquibase formatted sql

--changeset studio:view-crm-app-industries runOnChange:true splitStatements:false stripComments:false
--comment: Industries to choose from. One that is not active stays at companies that have it.
set local role crm_owner;

create or replace view crm_app.industries as
select d.code, d.name, d.position, d.is_active
from crm.industries as d;

reset role;
