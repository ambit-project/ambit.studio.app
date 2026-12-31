--liquibase formatted sql

--changeset studio:function-delivery-app-clients-count runOnChange:true splitStatements:false stripComments:false
--comment: How many clients the same filters find. Asked only when somebody wants to know.
set local role app_owner;

create or replace function delivery_app.clients_count(p_q text default null, p_has_projects boolean default null)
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
    from delivery.clients as c
    where (v_pattern is null or c.name ilike v_pattern)
      and (p_has_projects is null
           or exists (select 1 from delivery.projects as p where p.client_id = c.id) = p_has_projects);
end
$$;
comment on function delivery_app.clients_count is 'How many clients the list finds with the same filters. A filter that is left
    out does not limit anything. q looks for a part of the name. hasProjects false counts clients without any project.';

reset role;
