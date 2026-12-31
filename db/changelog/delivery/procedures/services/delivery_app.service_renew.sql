--liquibase formatted sql

--changeset studio:procedure-delivery-app-service-renew runOnChange:true splitStatements:false stripComments:false
--comment: Paid for the next month or year, counted from the old date and not from today, so a late renewal gives nothing for free.
--comment: The client has to pay for that time. From the last day of a longer month it goes to the last day of a shorter one. The version stops a second click.
set local role app_owner;

create or replace procedure delivery_app.service_renew(p_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_service delivery.project_services;
    v_renews_on date;
begin
    perform auth_internal.require_permission('projects.manage');
    v_service := delivery.active_service_lock(p_id, p_row_version);
    if v_service.renews_on is null then
        raise exception 'This service has no date of renewal.' using errcode = 'U1052';
    end if;

    update delivery.project_services
    set renews_on = v_service.renews_on + delivery.billing_period(v_service.billing)
    where id = p_id
    returning renews_on into v_renews_on;
    perform delivery.service_charge(v_service, daterange(v_service.renews_on, v_renews_on));

    select t.xmin::text::bigint into p_row_version from delivery.project_services as t where t.id = p_id;
end
$$;
comment on procedure delivery_app.service_renew is 'Moves renewsOn of an active service one month or year ahead, and charges the
    client for that time. It counts from the old day and not from today, so a service that is late by a few periods has to be
    renewed a few times. A service that is paid for once cannot be renewed.';

reset role;
