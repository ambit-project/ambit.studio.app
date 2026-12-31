--liquibase formatted sql

--changeset studio:function-audit-app-operation runOnChange:true splitStatements:false stripComments:false
--comment: All that was changed together with this one, a hundred at a time, and how many there are.
set local role app_owner;

create or replace function audit_app.operation(p_change_id bigint, p_after_id bigint default 0)
    returns table (
        id bigint, changed_at timestamptz, actor_id uuid, actor_name text, table_schema text, table_name text, row_id uuid,
        record_name text, kind text, before jsonb, after jsonb, total bigint)
    language plpgsql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_changed_at timestamptz;
    v_actor_id   uuid;
    v_total      bigint;
begin
    -- The time of an entry is the beginning of its transaction, so it is the same in the whole operation. The view asks for the
    -- permission.
    select c.changed_at, c.actor_id into v_changed_at, v_actor_id from audit_app.changes as c where c.id = p_change_id;

    select count(*) into v_total
    from audit_app.changes as c
    where c.changed_at = v_changed_at and c.actor_id = v_actor_id;

    return query
    select c.id, c.changed_at, c.actor_id, c.actor_name::text, c.table_schema::text, c.table_name::text, c.row_id,
           c.record_name, c.kind::text, c.before, c.after, v_total
    from audit_app.changes as c
    where c.changed_at = v_changed_at and c.actor_id = v_actor_id and c.id > p_after_id
    order by c.id
    limit 100;
end
$$;
comment on function audit_app.operation is 'All that was changed in the same operation as one change, also in other tables, from
    the oldest and at most 100 at a time. For the next ones send the last id as afterId. total says how many there are together.';

reset role;
