--liquibase formatted sql

--changeset studio:function-crm-app-offers-count runOnChange:true splitStatements:false stripComments:false
--comment: How many offers the same filters find. Asked only when somebody wants to know. It reads the view of the list, which is
--comment: made later, so PL/pgSQL is needed: it looks for the view when it runs.
set local role app_owner;

create or replace function crm_app.offers_count(
    p_q text default null, p_status text default null)
    returns table (total bigint)
    language plpgsql
    stable
    security definer
    -- A new plan for each call: filters that are null disappear from it.
    set plan_cache_mode = force_custom_plan
    set search_path = pg_catalog, pg_temp
as $$
declare
    -- Null without a phrase, because joining a text with null gives null. A backslash before % and _ makes them ordinary characters.
    v_pattern text := '%' || regexp_replace(btrim(p_q), '([\\%_])', '\\\1', 'g') || '%';
begin
    return query
    select count(*)
    from crm_app.offers as o
    where (v_pattern is null or o.number ilike v_pattern or o.company_name ilike v_pattern)
      and (p_status is null or o.status = p_status);
end
$$;
comment on function crm_app.offers_count is 'How many offers the list finds with the same filters, among those that the person may
    see. A filter that is left out does not limit anything. q looks for a part of the number or of the name of the company.';

reset role;
