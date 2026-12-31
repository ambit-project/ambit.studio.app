--liquibase formatted sql

--changeset studio:function-crm-lead-search-rename runOnChange:true splitStatements:false stripComments:false
--comment: A new name of a company, in the texts to find its leads by.
set local role app_owner;

create or replace function crm.lead_search_rename() returns trigger
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
begin
    -- Not through crm.leads: its policy would hide the leads of others from the person who changes the name.
    update crm.lead_search set company_name = new.name where company_id = new.id;
    return null;
end
$$;

reset role;
