--liquibase formatted sql

--changeset studio:function-delivery-service-close runOnChange:true splitStatements:false stripComments:false
--comment: Ends a service. Returns the new version.
set local role delivery_owner;

create or replace function delivery.service_close(p_id uuid, p_status text, p_row_version bigint) returns bigint
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_row_version bigint;
begin
    perform delivery.active_service_lock(p_id, p_row_version);
    update delivery.project_services set status = p_status where id = p_id;

    select t.xmin::text::bigint into v_row_version from delivery.project_services as t where t.id = p_id;
    return v_row_version;
end
$$;

reset role;
