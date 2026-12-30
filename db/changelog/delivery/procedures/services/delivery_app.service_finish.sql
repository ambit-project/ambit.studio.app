--liquibase formatted sql

--changeset studio:procedure-delivery-app-service-finish runOnChange:true splitStatements:false stripComments:false
--comment: The work is done, or the client does not need the service any more.
set local role delivery_owner;

create or replace procedure delivery_app.service_finish(p_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    perform auth_internal.require_permission('projects.manage');
    p_row_version := delivery.service_close(p_id, 'finished', p_row_version);
end
$$;

reset role;
