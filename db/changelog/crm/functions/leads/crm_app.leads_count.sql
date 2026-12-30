--liquibase formatted sql

--changeset studio:function-crm-app-leads-count runOnChange:true splitStatements:false stripComments:false
--comment: How many leads the same filters find. Asked only when somebody wants to know.
set local role crm_owner;

create or replace function crm_app.leads_count(p_q text default null, p_owner_id uuid default null, p_stage text default null)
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
    from crm.leads as l
    join crm.companies as c on c.id = l.company_id
    where (v_pattern is null or c.name ilike v_pattern)
      and (p_owner_id is null or l.owner_id = p_owner_id)
      and (p_stage is null or l.stage = p_stage);
end
$$;

reset role;
