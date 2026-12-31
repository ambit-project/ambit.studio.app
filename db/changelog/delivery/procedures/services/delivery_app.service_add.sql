--liquibase formatted sql

--changeset studio:procedure-delivery-app-service-add runOnChange:true splitStatements:false stripComments:false
--comment: A service in an open project. The client pays for the time until the first renewal, unless it was paid for elsewhere.
set local role app_owner;

-- The earlier one, without the first period, would stay next to this one.
drop procedure if exists delivery_app.service_add(uuid, text, text, numeric, text, out uuid, text, text, date);

create or replace procedure delivery_app.service_add(
    p_project_id uuid, p_kind text, p_name text, p_net_price numeric, p_billing text, out p_id uuid,
    p_currency_code text default 'PLN', p_domain_name text default null, p_renews_on date default null,
    p_charge_first_period boolean default true)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('projects.manage');
    v_name text := delivery.clean_text(p_name, 'name', 200, 'Enter the name of the service.');
    v_domain_name text := lower(delivery.clean_text(p_domain_name, 'domain_name', 253));
    v_service delivery.project_services;
begin
    perform delivery.check_service(p_kind, p_net_price, p_currency_code, p_billing, v_domain_name, p_renews_on);
    perform delivery.open_project_check(p_project_id);

    insert into delivery.project_services (project_id, kind, name, net_price, currency_code, billing, domain_name, renews_on)
    values (p_project_id, p_kind, v_name, p_net_price, p_currency_code, p_billing, v_domain_name, p_renews_on)
    returning * into v_service;
    p_id := v_service.id;

    if p_billing <> 'one_time' and p_charge_first_period then
        perform delivery.service_charge(v_service, daterange((p_renews_on - delivery.billing_period(p_billing))::date, p_renews_on));
    end if;
end
$$;
comment on procedure delivery_app.service_add is 'Adds a service to an open project. kind is software, it_service, cloud or
    domain. billing is one_time, monthly or yearly. netPrice is without VAT, for the whole work or for one period. A monthly or
    yearly one needs renewsOn, the day until which it is paid for, and the client is charged for the period before that day unless
    chargeFirstPeriod is false. A domain needs domainName and cannot be one_time. Work paid for once is charged when it is
    finished.';

reset role;
