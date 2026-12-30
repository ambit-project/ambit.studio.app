--liquibase formatted sql

--changeset studio:function-crm-app-leads-count runOnChange:true splitStatements:false stripComments:false
--comment: How many leads the same filters find. Asked only when somebody wants to know.
set local role app_owner;

-- The earlier one, with fewer filters, would stay next to this one.
drop function if exists crm_app.leads_count(text, uuid, text);

create or replace function crm_app.leads_count(
    p_q text default null, p_owner_id uuid default null, p_stage text default null, p_currency_code text default null,
    p_closed_at_from timestamptz default null, p_closed_at_to timestamptz default null)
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
    from crm.leads as l
    join crm.companies as c on c.id = l.company_id
    where (v_pattern is null or c.name ilike v_pattern)
      and (p_owner_id is null or l.owner_id = p_owner_id)
      and (p_stage is null or l.stage = p_stage)
      and (p_currency_code is null or l.currency_code = p_currency_code)
      and (p_closed_at_from is null or l.closed_at >= p_closed_at_from)
      and (p_closed_at_to is null or l.closed_at < p_closed_at_to);
end
$$;

reset role;
