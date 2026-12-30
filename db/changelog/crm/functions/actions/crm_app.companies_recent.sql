--liquibase formatted sql

--changeset studio:function-crm-app-companies-recent runOnChange:true splitStatements:false stripComments:false
--comment: The companies with which the person who asks has worked lately, the latest first.
set local role app_owner;

create or replace function crm_app.companies_recent(p_limit integer default 5)
    returns table (id uuid, name text, tax_id text)
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    select c.id, c.name::text, c.tax_id::text
    from crm.recent_companies as r
    join crm.companies as c on c.id = r.company_id
    where r.user_id = auth_internal.actor_id()
    order by r.chosen_at desc, c.id
    limit greatest(1, least(p_limit, 50))
$$;

reset role;
