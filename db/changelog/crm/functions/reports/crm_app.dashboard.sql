--liquibase formatted sql

--changeset studio:function-crm-app-dashboard runOnChange:true splitStatements:false stripComments:false
--comment: What waits for the person who asks: always one row. Tasks are their own, and leads are those they may see, so a
--comment: manager watches over all of them. Overdue is what should have started, as in the calendar. The day ends in Poland.
set local role app_owner;

create or replace function crm_app.dashboard()
    returns table (overdue_count bigint, today_count bigint, open_leads_count bigint, leads_without_next_step_count bigint)
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    with mine as (
        select count(*) filter (where a.starts_at < now()) as overdue_count,
               count(*) filter (where a.starts_at >= now()) as today_count
        from crm.activities as a
        where a.starts_at < (date_trunc('day', now() at time zone 'Europe/Warsaw') + interval '1 day') at time zone 'Europe/Warsaw'
          and a.done_at is null and a.assignee_id = auth_internal.actor_id()
    ), leads as (
        select count(*) as open_leads_count,
               count(*) filter (where not exists (
                   select 1 from crm.activities as a where a.lead_id = l.id and a.done_at is null
               )) as leads_without_next_step_count
        from crm.leads as l
        where l.closed_at is null
    )
    select m.overdue_count, m.today_count, l.open_leads_count, l.leads_without_next_step_count
    from mine as m
    cross join leads as l
$$;
comment on function crm_app.dashboard is 'What waits for the person who asks, always in one row. overdueCount and todayCount are
    their own activities that are not done: those that should have started already, and those still to start today, by the day in
    Poland. The leads are all the open ones that the person may see.';

reset role;
