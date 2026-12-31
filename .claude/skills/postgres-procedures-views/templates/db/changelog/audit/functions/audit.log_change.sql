--liquibase formatted sql

--changeset studio:function-audit-log-change runOnChange:true splitStatements:false stripComments:false
--comment: The history of every followed table. A new column has history unless the trigger of its table leaves it out.
set local role app_owner;

create or replace function audit.log_change() returns trigger
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    -- The first argument names the column with the id, the others the columns without history.
    v_row_id uuid  := to_jsonb(coalesce(new, old)) ->> tg_argv[0];
    v_before jsonb := coalesce(to_jsonb(old) - tg_argv, '{}');
    v_after  jsonb := coalesce(to_jsonb(new) - tg_argv, '{}');
    v_actor_id uuid := auth_internal.actor_id();
begin
    if tg_op = 'UPDATE' then
        -- Takes the row apart into columns, keeps those with a different value, and puts them together again: once old, once new.
        select coalesce(jsonb_object_agg(key, value), '{}'), coalesce(jsonb_object_agg(key, v_after -> key), '{}')
        into v_before, v_after
        from jsonb_each(v_before)
        where value is distinct from v_after -> key;

        -- Only columns without history have changed.
        if v_after = '{}' then
            return null;
        end if;
    end if;

    if v_actor_id is null then
        raise exception 'No actor in this transaction.' using errcode = 'U0001';
    end if;
    insert into audit.change_log (table_schema, table_name, row_id, before, after, actor_id, source)
    values (
        tg_table_schema, tg_table_name, v_row_id, v_before, v_after, v_actor_id,
        -- Set by the service, together with the person. Without the setting it is null.
        nullif(current_setting('app.source', true), ''));
    return null;
end
$$;

reset role;
