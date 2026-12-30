--liquibase formatted sql

--changeset studio:function-delivery-project-lock runOnChange:true splitStatements:false stripComments:false
--comment: The project as somebody has seen it. Others wait until the end of the transaction.
set local role delivery_owner;

create or replace function delivery.project_lock(p_id uuid, p_row_version bigint) returns delivery.projects
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_row delivery.projects;
    v_row_version bigint;
begin
    -- xmin is the transaction that wrote this version of the row, so it changes with every update by itself. It has no direct cast
    -- to a number. The lock holds until the end of the transaction, so nobody can change the row after this check.
    select t.xmin::text::bigint into v_row_version from delivery.projects as t where t.id = p_id for update;
    if not found then
        raise exception 'This project does not exist.' using errcode = 'U1411';
    end if;
    if v_row_version is distinct from p_row_version then
        raise exception 'Someone changed this project in the meantime. Reload it and try again.' using errcode = 'U1901';
    end if;
    select t.* into v_row from delivery.projects as t where t.id = p_id;
    return v_row;
end
$$;

reset role;
