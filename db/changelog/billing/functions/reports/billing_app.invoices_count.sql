--liquibase formatted sql

--changeset studio:function-billing-app-invoices-count runOnChange:true splitStatements:false stripComments:false
--comment: How many invoices the same filters find. Asked only when somebody wants to know. It reads the view of the list, which is
--comment: made later, so PL/pgSQL is needed: it looks for the view when it runs.
set local role app_owner;

create or replace function billing_app.invoices_count(
    p_q text default null, p_status text default null, p_kind text default null, p_client_id uuid default null)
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
    from billing_app.invoices as i
    where (v_pattern is null or i.number ilike v_pattern or i.client_name ilike v_pattern)
      and (p_status is null or i.status = p_status)
      and (p_kind is null or i.kind = p_kind)
      and (p_client_id is null or i.client_id = p_client_id);
end
$$;
comment on function billing_app.invoices_count is 'How many invoices the list finds with the same filters. A filter that is left
    out does not limit anything. q looks for a part of the number or of the name of the client. kind is invoice or correction.';

reset role;
