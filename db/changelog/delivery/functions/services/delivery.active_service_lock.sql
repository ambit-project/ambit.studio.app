--liquibase formatted sql

--changeset studio:function-delivery-active-service-lock runOnChange:true splitStatements:false stripComments:false
--comment: An active service as somebody has seen it. Others wait until the end of the transaction.
set local role delivery_owner;

create or replace function delivery.active_service_lock(p_id uuid, p_row_version bigint) returns delivery.project_services
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_row delivery.project_services;
    v_row_version bigint;
begin
    -- The project first, as everywhere, so two people never wait for each other.
    perform 1
    from delivery.projects as p
    where p.id = (select t.project_id from delivery.project_services as t where t.id = p_id)
    for update;
    -- xmin is the transaction that wrote this version of the row, so it changes with every update by itself. It has no direct cast
    -- to a number. The lock holds until the end of the transaction, so nobody can change the row after this check.
    select t.xmin::text::bigint into v_row_version from delivery.project_services as t where t.id = p_id for update;
    if not found then
        raise exception 'This service does not exist.' using errcode = 'U1412';
    end if;
    if v_row_version is distinct from p_row_version then
        raise exception 'Someone changed this service in the meantime. Reload it and try again.' using errcode = 'U1901';
    end if;
    select t.* into v_row from delivery.project_services as t where t.id = p_id;
    if v_row.status <> 'active' then
        raise exception 'This service has ended and cannot be changed.' using errcode = 'U1924';
    end if;
    return v_row;
end
$$;

reset role;
