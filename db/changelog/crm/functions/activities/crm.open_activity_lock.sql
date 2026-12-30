--liquibase formatted sql

--changeset studio:function-crm-open-activity-lock runOnChange:true splitStatements:false stripComments:false
--comment: The activity as somebody has seen it. What is done stays as it was.
set local role app_owner;

create or replace function crm.open_activity_lock(p_id uuid, p_row_version bigint) returns crm.activities
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_activity crm.activities;
    v_row_version bigint;
begin
    -- xmin is the transaction that wrote this version of the row, so it changes with every update by itself. It has no direct cast
    -- to a number. The lock holds until the end of the transaction, so nobody can change the row after this check.
    select a.xmin::text::bigint into v_row_version from crm.activities as a where a.id = p_id for update;
    if not found then
        raise exception 'This activity does not exist.' using errcode = 'U1405';
    end if;
    if v_row_version is distinct from p_row_version then
        raise exception 'Someone changed this activity in the meantime. Reload it and try again.' using errcode = 'U1901';
    end if;
    select a.* into v_activity from crm.activities as a where a.id = p_id;
    if v_activity.done_at is not null then
        raise exception 'This is already done and cannot be changed.' using errcode = 'U1913';
    end if;
    return v_activity;
end
$$;

reset role;
