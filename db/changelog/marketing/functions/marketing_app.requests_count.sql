--liquibase formatted sql

--changeset studio:function-marketing-app-requests-count runOnChange:true splitStatements:false stripComments:false
--comment: How many requests the same filters find. Asked only when somebody wants to know.
set local role app_owner;

create or replace function marketing_app.requests_count(
    p_q text default null, p_status text default null, p_kind text default null, p_ordered_by uuid default null,
    p_assignee_id uuid default null)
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
    from marketing.requests as r
    where (v_pattern is null or r.title ilike v_pattern)
      and (p_status is null or r.status = p_status)
      and (p_kind is null or r.kind = p_kind)
      and (p_ordered_by is null or r.ordered_by = p_ordered_by)
      and (p_assignee_id is null or r.assignee_id = p_assignee_id);
end
$$;
comment on function marketing_app.requests_count is 'How many requests the list finds with the same filters. A filter that is left
    out does not limit anything. q looks for a part of the title.';

reset role;
