--liquibase formatted sql

--changeset studio:function-presales-app-prospects-count runOnChange:true splitStatements:false stripComments:false
--comment: How many prospects the same filters find. Asked only when somebody wants to know.
set local role app_owner;

create or replace function presales_app.prospects_count(
    p_q text default null, p_temperature text default null, p_status text default null, p_is_open boolean default null,
    p_taker_id uuid default null, p_created_by uuid default null)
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
    from crm.prospects as p
    where (v_pattern is null or p.name ilike v_pattern or p.tax_id ilike v_pattern)
      and (p_temperature is null or p.temperature = p_temperature)
      and (p_status is null or p.status = p_status)
      and (p_is_open is null or (p.status in ('new', 'taken')) = p_is_open)
      and (p_taker_id is null or p.taker_id = p_taker_id)
      and (p_created_by is null or p.created_by = p_created_by);
end
$$;
comment on function presales_app.prospects_count is 'How many prospects the list finds with the same filters. A filter that is
    left out does not limit anything. q looks for a part of the name or of the tax number. isOpen true counts the new and the
    taken ones.';

reset role;
