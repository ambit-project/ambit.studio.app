--liquibase formatted sql

--changeset studio:procedure-delivery-app-service-cancel runOnChange:true splitStatements:false stripComments:false
--comment: The service will not be delivered.
set local role app_owner;

create or replace procedure delivery_app.service_cancel(p_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    perform auth_internal.require_permission('projects.manage');
    p_row_version := delivery.service_close(p_id, 'cancelled', p_row_version);
end
$$;
comment on procedure delivery_app.service_cancel is 'Ends an active service that will not be delivered. Nothing is charged, and
    what was charged before stays. An ended service cannot be changed or opened again.';

reset role;
