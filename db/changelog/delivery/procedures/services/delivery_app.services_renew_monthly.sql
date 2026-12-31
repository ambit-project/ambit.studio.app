--liquibase formatted sql

--changeset studio:procedure-delivery-app-services-renew-monthly runOnChange:true splitStatements:false stripComments:false
--comment: One more month for each monthly service that is paid for until some day of this month, or until an earlier one. All in one
--comment: statement. What is late by several months gets one, so it stays on the list and somebody looks at it.
set local role app_owner;

create or replace procedure delivery_app.services_renew_monthly(out p_renewed_count integer)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_next_month date := date_trunc('month', now() at time zone 'Europe/Warsaw') + interval '1 month';
begin
    perform auth_internal.require_permission('projects.manage');

    with due as (
        select s.id
        from delivery.project_services as s
        join delivery.projects as p on p.id = s.project_id
        where s.status = 'active' and s.billing = 'monthly' and s.renews_on < v_next_month
          -- One that is charged further than its day says must not stop the others. Renewing it alone explains why.
          and not exists (
              select from delivery.charges as c
              where c.service_id = s.id
                and c.period && daterange(s.renews_on, (s.renews_on + delivery.billing_period(s.billing))::date)
          )
        -- Always in the same order, so two people who do it at once wait for each other only one way.
        order by p.id, s.id
        for update of p, s
    ), renewed as (
        update delivery.project_services as s
        set renews_on = s.renews_on + delivery.billing_period(s.billing)
        from due
        where s.id = due.id
        returning new.id, new.name, new.domain_name, new.net_price, new.currency_code, daterange(old.renews_on, new.renews_on) as period
    ), charged as (
        insert into delivery.charges (service_id, name, domain_name, net_price, currency_code, period)
        select r.id, r.name, r.domain_name, r.net_price, r.currency_code, r.period
        from renewed as r
        where r.net_price > 0
    )
    select count(*) into p_renewed_count from renewed;
end
$$;
comment on procedure delivery_app.services_renew_monthly is 'Renews at once all active monthly services with renewsOn in this
    month or earlier, each of them by one month, and charges the clients for it. One that is late by several months gets only one.
    One that is already charged for that time is left out. renewedCount says how many were renewed, also zero.';

reset role;
