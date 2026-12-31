--liquibase formatted sql

--changeset studio:trigger-crm-companies-search runOnChange:true splitStatements:false stripComments:false
--comment: A company with a new name is found by it also on the list of leads.
set local role app_owner;

create or replace trigger companies_search
    after update of name on crm.companies
    for each row when (new.name <> old.name) execute function crm.lead_search_rename();

reset role;
