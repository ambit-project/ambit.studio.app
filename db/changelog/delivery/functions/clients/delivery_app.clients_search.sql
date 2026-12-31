--liquibase formatted sql

--changeset studio:function-delivery-app-clients-search runOnChange:true splitStatements:false stripComments:false
--comment: A short list for choosing a client of a new project, so only active ones. In the text % and _ mean themselves.
set local role app_owner;

create or replace function delivery_app.clients_search(p_text text, p_limit integer default 20)
    returns table (id uuid, name text)
    language plpgsql
    stable
    security definer
    -- A new plan for each phrase: the choice of the trigram index depends on what is in it.
    set plan_cache_mode = force_custom_plan
    set search_path = pg_catalog, pg_temp
as $$
declare
    -- Puts a backslash before % and _, so they are not wildcards.
    v_pattern text := '%' || regexp_replace(btrim(p_text), '([\\%_])', '\\\1', 'g') || '%';
begin
    return query
    select c.id, c.name::text
    from delivery.clients as c
    where c.is_active and c.name ilike v_pattern
    order by c.name, c.id
    limit greatest(1, least(p_limit, 50));
end
$$;
comment on function delivery_app.clients_search is 'A short list for choosing the client of a new project, by a part of the name,
    so only active ones. limit is 20 when it is left out, and at most 50.';

reset role;
