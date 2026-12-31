--liquibase formatted sql

--changeset studio:view-crm-app-company-sizes runOnChange:true splitStatements:false stripComments:false
--comment: Sizes of companies to choose from. One that is not active stays at companies that have it.
set local role app_owner;

create or replace view crm_app.company_sizes as
select d.code, d.name, d.position, d.is_active
from crm.company_sizes as d;
comment on view crm_app.company_sizes is 'Sizes of companies to choose from, by the number of people who work there. One with
    isActive false cannot be chosen any more, but companies that have it keep it. Sort by position.';

reset role;
