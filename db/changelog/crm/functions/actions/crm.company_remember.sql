--liquibase formatted sql

--changeset studio:function-crm-company-remember runOnChange:true splitStatements:false stripComments:false
--comment: Puts the company first on the list of recent ones of a person.
set local role app_owner;

create or replace function crm.company_remember(p_user_id uuid, p_company_id uuid) returns void
    language sql
    set search_path = pg_catalog, pg_temp
as $$
    insert into crm.recent_companies as r (user_id, company_id) values (p_user_id, p_company_id)
    on conflict (user_id, company_id) do update set chosen_at = excluded.chosen_at
$$;

reset role;
