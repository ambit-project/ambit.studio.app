--liquibase formatted sql

--changeset studio:function-delivery-app-clients-count runOnChange:true splitStatements:false stripComments:false
--comment: How many clients the same filters find. Asked only when somebody wants to know.
set local role delivery_owner;

create or replace function delivery_app.clients_count(p_q text default null, p_has_projects boolean default null)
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
    from delivery.clients as c
    where (v_pattern is null or c.name ilike v_pattern)
      and (p_has_projects is null
           or exists (select 1 from delivery.projects as p where p.client_id = c.id) = p_has_projects);
end
$$;

reset role;
