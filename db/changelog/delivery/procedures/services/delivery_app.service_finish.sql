--liquibase formatted sql

--changeset studio:procedure-delivery-app-service-finish runOnChange:true splitStatements:false stripComments:false
--comment: The work is done and the client has to pay for it, or the client does not need the service any more. What is paid for
--comment: each month or year was charged when it was renewed.
set local role app_owner;

create or replace procedure delivery_app.service_finish(p_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_service delivery.project_services;
begin
    perform auth_internal.require_permission('projects.manage');
    v_service := delivery.active_service_lock(p_id, p_row_version);
    if v_service.billing = 'one_time' then
        perform delivery.service_charge(v_service, null);
    end if;
    p_row_version := delivery.service_close(p_id, 'finished', p_row_version);
end
$$;
comment on procedure delivery_app.service_finish is 'Ends an active service. When it is paid for once, the client is charged for
    it now. A monthly or yearly one was already charged when it was renewed, so nothing more is charged. An ended service cannot
    be changed or opened again.';

reset role;
