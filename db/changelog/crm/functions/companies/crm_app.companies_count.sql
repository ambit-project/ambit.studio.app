--liquibase formatted sql

--changeset studio:function-crm-app-companies-count runOnChange:true splitStatements:false stripComments:false
--comment: How many companies the same filters find. Asked only when somebody wants to know.
set local role app_owner;

-- The earlier ones would stay next to this one.
drop function if exists crm_app.companies_count(text);
drop function if exists crm_app.companies_count(text, text, text, text);

create or replace function crm_app.companies_count(
    p_q text default null, p_country_code text default null, p_industry_code text default null, p_size_code text default null,
    p_responsible_id uuid default null, p_has_responsible boolean default null)
    returns table (total bigint)
    language plpgsql
    stable
    security definer
    -- A new plan for each call: filters that are null disappear from it, and the others can use their indexes.
    set plan_cache_mode = force_custom_plan
    set search_path = pg_catalog, pg_temp
as $$
declare
    -- Null without a phrase, because joining a text with null gives null. A backslash before % and _ makes them ordinary characters.
    v_pattern text := '%' || regexp_replace(btrim(p_q), '([\\%_])', '\\\1', 'g') || '%';
begin
    return query
    select count(*)
    from crm.companies as c
    where (v_pattern is null or c.name ilike v_pattern or c.tax_id ilike v_pattern)
      and (p_country_code is null or c.country_code = p_country_code)
      and (p_industry_code is null or c.industry_code = p_industry_code)
      and (p_size_code is null or c.size_code = p_size_code)
      and (p_responsible_id is null or c.responsible_id = p_responsible_id)
      and (p_has_responsible is null or (c.responsible_id is not null) = p_has_responsible);
end
$$;
comment on function crm_app.companies_count is 'How many companies the list finds with the same filters. A filter that is left out
    does not limit anything. q looks for a part of the name or of the tax number. hasResponsible false counts companies that
    nobody looks after.';

reset role;
