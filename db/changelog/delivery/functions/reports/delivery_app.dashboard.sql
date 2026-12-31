--liquibase formatted sql

--changeset studio:function-delivery-app-dashboard runOnChange:true splitStatements:false stripComments:false
--comment: What waits for the person who asks: always one row. Projects are their own, and renewals are of everybody, because a lost
--comment: domain hurts more than two people looking at it. Days are those in Poland.
set local role app_owner;

create or replace function delivery_app.dashboard()
    returns table (
        open_projects_count bigint, late_projects_count bigint, overdue_renewals_count bigint, coming_renewals_count bigint)
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    with today as (
        select (now() at time zone 'Europe/Warsaw')::date as day
    ), mine as (
        select count(*) as open_projects_count,
               count(*) filter (where p.ends_on < t.day) as late_projects_count
        from today as t
        cross join delivery.projects as p
        where p.manager_id = auth_internal.actor_id() and p.status in ('planned', 'active', 'on_hold')
    ), renewals as (
        select count(*) filter (where s.renews_on < t.day) as overdue_renewals_count,
               count(*) filter (where s.renews_on >= t.day) as coming_renewals_count
        from today as t
        join delivery.project_services as s on s.renews_on <= t.day + 14
        where s.status = 'active'
    )
    select m.open_projects_count, m.late_projects_count, r.overdue_renewals_count, r.coming_renewals_count
    from mine as m
    cross join renewals as r
$$;
comment on function delivery_app.dashboard is 'What waits for the person who asks, always in one row. The projects are the open
    ones that they lead, and the late ones are past their endsOn. The renewals are of all projects: those after their day, and
    those from today to 14 days ahead. Days are counted in Poland.';

reset role;
