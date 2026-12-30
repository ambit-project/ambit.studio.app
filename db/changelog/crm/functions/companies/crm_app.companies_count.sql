--liquibase formatted sql

--changeset studio:function-crm-app-companies-count runOnChange:true splitStatements:false stripComments:false
--comment: How many companies the same ?q= finds. Asked only when somebody wants to know.
set local role crm_owner;

create or replace function crm_app.companies_count(p_q text default null)
    returns table (total bigint)
    language plpgsql
    stable
    security definer
    set plan_cache_mode = force_custom_plan
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_pattern text := '%' || regexp_replace(btrim(p_q), '([\\%_])', '\\\1', 'g') || '%';
begin
    return query
    select count(*)
    from crm.companies as c
    where v_pattern is null or c.name ilike v_pattern or c.tax_id ilike v_pattern;
end
$$;

reset role;
