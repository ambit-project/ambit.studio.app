--liquibase formatted sql

--changeset studio:function-audit-app-changes-count runOnChange:true splitStatements:false stripComments:false
--comment: How many changes the same filters find. Asked only when somebody wants to know.
set local role app_owner;

create or replace function audit_app.changes_count(
    p_actor_id uuid default null, p_table_schema text default null, p_table_name text default null,
    p_kind text default null, p_row_id uuid default null, p_changed_at_from timestamptz default null,
    p_changed_at_to timestamptz default null)
    returns table (total bigint)
    language plpgsql
    stable
    security definer
    -- A new plan for each call: filters that are null disappear from it, and the others can use their indexes.
    set plan_cache_mode = force_custom_plan
    set search_path = pg_catalog, pg_temp
as $$
begin
    return query
    select count(*)
    from audit_app.changes as c
    where (p_actor_id is null or c.actor_id = p_actor_id)
      and (p_table_schema is null or c.table_schema = p_table_schema)
      and (p_table_name is null or c.table_name = p_table_name)
      and (p_kind is null or c.kind = p_kind)
      and (p_row_id is null or c.row_id = p_row_id)
      and (p_changed_at_from is null or c.changed_at >= p_changed_at_from)
      and (p_changed_at_to is null or c.changed_at < p_changed_at_to);
end
$$;
comment on function audit_app.changes_count is 'How many changes the list finds with the same filters. A filter that is left out
    does not limit anything. kind is added, changed or removed. changedAtFrom is included and changedAtTo is not.';

reset role;
