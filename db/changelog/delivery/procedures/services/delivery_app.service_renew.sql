--liquibase formatted sql

--changeset studio:procedure-delivery-app-service-renew runOnChange:true splitStatements:false stripComments:false
--comment: Paid for the next month or year, counted from the old date and not from today, so a late renewal gives nothing for free.
--comment: From the last day of a longer month it goes to the last day of a shorter one. The version stops a second click.
set local role delivery_owner;

create or replace procedure delivery_app.service_renew(p_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_service delivery.project_services;
begin
    perform auth_internal.require_permission('projects.manage');
    v_service := delivery.active_service_lock(p_id, p_row_version);
    if v_service.renews_on is null then
        raise exception 'This service has no date of renewal.' using errcode = 'U1052';
    end if;

    update delivery.project_services
    set renews_on = v_service.renews_on + case v_service.billing when 'monthly' then interval '1 month' else interval '1 year' end
    where id = p_id;

    select t.xmin::text::bigint into p_row_version from delivery.project_services as t where t.id = p_id;
end
$$;

reset role;
