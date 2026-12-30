--liquibase formatted sql

--changeset studio:procedure-billing-internal-charge-apply runOnChange:true splitStatements:false stripComments:false
--comment: Writes a charge that came from delivery. It never changes there, so the same one again does nothing.
set local role billing_owner;

create or replace procedure billing_internal.charge_apply(
    p_id uuid, p_client_id uuid, p_service_id uuid, p_project_code text, p_name text, p_domain_name text, p_net_price numeric,
    p_currency_code text, p_period_from date, p_period_to date, p_charged_at timestamptz)
    language sql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    insert into billing.charges (
        id, client_id, service_id, project_code, name, domain_name, net_price, currency_code, period, charged_at)
    values (
        p_id, p_client_id, p_service_id, p_project_code, p_name, p_domain_name, p_net_price, p_currency_code,
        -- Without this, work paid for once would have a period from the beginning to the end of the world.
        case when p_period_from is not null then daterange(p_period_from, p_period_to) end, p_charged_at)
    on conflict (id) do nothing
$$;

grant execute on procedure billing_internal.charge_apply to studio_billing;

reset role;
