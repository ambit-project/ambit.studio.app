--liquibase formatted sql

--changeset studio:function-billing-app-payments-count runOnChange:true splitStatements:false stripComments:false
--comment: How many payments the same filters find. Asked only when somebody wants to know. PL/pgSQL, because the view is made later.
set local role app_owner;

create or replace function billing_app.payments_count(p_q text default null, p_status text default null)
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
    from billing_app.payments as p
    where (v_pattern is null or p.client_name ilike v_pattern or p.title ilike v_pattern)
      and (p_status is null or p.status = p_status);
end
$$;
comment on function billing_app.payments_count is 'How many payments the list finds with the same filters. A filter that is left
    out does not limit anything. q looks for a part of the name of the client or of the title. status is received or withdrawn.';

reset role;
