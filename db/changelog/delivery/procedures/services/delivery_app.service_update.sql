--liquibase formatted sql

--changeset studio:procedure-delivery-app-service-update runOnChange:true splitStatements:false stripComments:false
--comment: All fields together, as on the form. Moving the day of renewal by hand charges nothing: it is for mistakes. In a closed project a service can still change, but not into new work.
set local role app_owner;

create or replace procedure delivery_app.service_update(
    p_id uuid, p_kind text, p_name text, p_net_price numeric, p_currency_code text, p_billing text, inout p_row_version bigint,
    p_domain_name text default null, p_renews_on date default null)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('projects.manage');
    v_name text := delivery.clean_text(p_name, 'name', 200, 'Enter the name of the service.');
    v_domain_name text := lower(delivery.clean_text(p_domain_name, 'domain_name', 253));
    v_service delivery.project_services := delivery.active_service_lock(p_id, p_row_version);
begin
    perform delivery.check_service(p_kind, p_net_price, p_currency_code, p_billing, v_domain_name, p_renews_on);
    if (v_service.kind, v_service.name, v_service.net_price, v_service.currency_code, v_service.billing,
        v_service.domain_name, v_service.renews_on)
        is not distinct from (p_kind, v_name, p_net_price, p_currency_code, p_billing, v_domain_name, p_renews_on) then
        return;
    end if;
    if p_billing = 'one_time' then
        perform delivery.open_project_check(v_service.project_id);
    end if;

    update delivery.project_services
    set kind = p_kind, name = v_name, net_price = p_net_price, currency_code = p_currency_code, billing = p_billing,
        domain_name = v_domain_name, renews_on = p_renews_on
    where id = p_id;

    select t.xmin::text::bigint into p_row_version from delivery.project_services as t where t.id = p_id;
end
$$;
comment on procedure delivery_app.service_update is 'Changes an active service. Send all the fields, because an optional one that
    is left out becomes empty. Nothing is charged, also when renewsOn is moved, so this is for correcting mistakes. To renew use
    service-renew. In a closed project a service cannot be changed into one that is paid for once.';

reset role;
