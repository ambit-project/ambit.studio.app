--liquibase formatted sql

--changeset studio:function-crm-app-companies-recent runOnChange:true splitStatements:false stripComments:false
--comment: What to suggest before anything is typed: companies with which the person who asks has worked lately, the latest
--comment: first, and then the newest ones, so somebody who starts today does not see an empty list.
set local role app_owner;

create or replace function crm_app.companies_recent(p_limit integer default 25)
    returns table (id uuid, name text, tax_id text)
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    select c.id, c.name::text, c.tax_id::text
    from crm.companies as c
    left join crm.recent_companies as r on r.company_id = c.id and r.user_id = auth_internal.actor_id()
    order by r.chosen_at desc nulls last, c.created_at desc, c.id
    limit greatest(1, least(p_limit, 50))
$$;
comment on function crm_app.companies_recent is 'What to suggest before anything is typed: companies with which the person who
    asks has worked lately, the latest first, and then the newest ones. limit is 25 when it is left out, and at most 50.';

reset role;
