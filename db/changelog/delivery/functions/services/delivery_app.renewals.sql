--liquibase formatted sql

--changeset studio:function-delivery-app-renewals runOnChange:true splitStatements:false stripComments:false
--comment: What has to be renewed in the next days, also what is late: then days_left is below zero. A closed project does not end
--comment: its domains, so they are here too.
set local role app_owner;

create or replace function delivery_app.renewals(p_days integer default 60)
    returns table (
        id uuid, project_id uuid, project_code text, project_name text, client_id uuid, client_name text, kind text, name text,
        domain_name text, net_price numeric, currency_code text, billing text, renews_on date, days_left integer, row_version bigint)
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    with today as (
        select (now() at time zone 'Europe/Warsaw')::date as day
    )
    select s.id, s.project_id, p.code::text, p.name::text, p.client_id, c.name::text, s.kind::text, s.name::text,
           s.domain_name::text, s.net_price, s.currency_code::text, s.billing::text, s.renews_on, s.renews_on - t.day,
           s.xmin::text::bigint
    from today as t
    join delivery.project_services as s on s.renews_on <= t.day + least(p_days, 3650)
    join delivery.projects as p on p.id = s.project_id
    join delivery.clients as c on c.id = p.client_id
    where s.status = 'active'
    order by s.renews_on, s.id
$$;
comment on function delivery_app.renewals is 'Active services that have to be renewed in the next days, and all that are late, the
    earliest first. days is 60 when it is left out. daysLeft is below zero for what is late. Services of closed projects are here
    too, because their domains do not end with the project.';

reset role;
