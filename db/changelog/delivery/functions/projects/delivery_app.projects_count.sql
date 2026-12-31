--liquibase formatted sql

--changeset studio:function-delivery-app-projects-count runOnChange:true splitStatements:false stripComments:false
--comment: How many projects the same filters find. Asked only when somebody wants to know.
set local role app_owner;

-- The earlier one, with fewer filters, would stay next to this one.
drop function if exists delivery_app.projects_count(text, uuid, uuid, text);

create or replace function delivery_app.projects_count(
    p_q text default null, p_client_id uuid default null, p_manager_id uuid default null, p_status text default null,
    p_is_open boolean default null)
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
    from delivery.projects as p
    join delivery.clients as c on c.id = p.client_id
    where (v_pattern is null or p.code ilike v_pattern or p.name ilike v_pattern or c.name ilike v_pattern)
      and (p_client_id is null or p.client_id = p_client_id)
      and (p_manager_id is null or p.manager_id = p_manager_id)
      and (p_status is null or p.status = p_status)
      and (p_is_open is null or (p.status in ('planned', 'active', 'on_hold')) = p_is_open);
end
$$;
comment on function delivery_app.projects_count is 'How many projects the list finds with the same filters. A filter that is left
    out does not limit anything. q looks for a part of the code, of the name or of the name of the client. isOpen true counts
    those that are planned, active or on hold.';

reset role;
