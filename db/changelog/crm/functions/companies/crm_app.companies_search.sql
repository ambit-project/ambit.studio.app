--liquibase formatted sql

--changeset studio:function-crm-app-companies-search runOnChange:true splitStatements:false stripComments:false
--comment: A short list for choosing a company. In the text % and _ mean themselves.
set local role app_owner;

create or replace function crm_app.companies_search(p_text text, p_limit integer default 20)
    returns table (id uuid, name text, tax_id text)
    language plpgsql
    stable
    security definer
    -- A new plan for each phrase: the choice of the trigram index depends on what is in it.
    set plan_cache_mode = force_custom_plan
    set search_path = pg_catalog, pg_temp
as $$
declare
    -- Puts a backslash before % and _, so they are not wildcards.
    v_pattern text := '%' || regexp_replace(btrim(p_text), '([\\%_])', '\\\1', 'g') || '%';
begin
    return query
    select c.id, c.name::text, c.tax_id::text
    from crm.companies as c
    where c.name ilike v_pattern or c.tax_id ilike v_pattern
    order by c.name, c.id
    limit greatest(1, least(p_limit, 50));
end
$$;
comment on function crm_app.companies_search is 'A short list for choosing a company, by a part of its name or tax number. limit
    is 20 when it is left out, and at most 50.';

reset role;
