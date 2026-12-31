--liquibase formatted sql

--changeset studio:function-crm-lead-search-keep runOnChange:true splitStatements:false stripComments:false
--comment: Keeps the text to find a lead by.
set local role app_owner;

create or replace function crm.lead_search_keep() returns trigger
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
begin
    insert into crm.lead_search (lead_id, company_id, title, company_name)
    select new.id, new.company_id, new.title, c.name
    from crm.companies as c
    where c.id = new.company_id
    -- Waits for somebody who is just changing the name. Otherwise the old one could stay here.
    for share
    on conflict (lead_id) do update
    set company_id = excluded.company_id, title = excluded.title, company_name = excluded.company_name;
    return null;
end
$$;

reset role;
