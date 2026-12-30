--liquibase formatted sql

--changeset studio:function-crm-app-dashboard runOnChange:true splitStatements:false stripComments:false
--comment: What waits for the person who asks: always one row. A day is a day in Poland.
set local role crm_owner;

create or replace function crm_app.dashboard()
    returns table (overdue_count bigint, today_count bigint, open_leads_count bigint, leads_without_next_step_count bigint)
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    with today as (
        select date_trunc('day', now() at time zone 'Europe/Warsaw') as day
    ), mine as (
        select count(*) filter (where a.starts_at < t.day at time zone 'Europe/Warsaw') as overdue_count,
               count(*) filter (where a.starts_at >= t.day at time zone 'Europe/Warsaw') as today_count
        from today as t
        join crm.activities as a on a.starts_at < (t.day + interval '1 day') at time zone 'Europe/Warsaw'
        where a.done_at is null and a.assignee_id = auth_internal.actor_id()
    ), leads as (
        select count(*) as open_leads_count,
               count(*) filter (where not exists (
                   select 1 from crm.activities as a where a.lead_id = l.id and a.done_at is null
               )) as leads_without_next_step_count
        from crm.leads as l
        where l.closed_at is null and l.owner_id = auth_internal.actor_id()
    )
    select m.overdue_count, m.today_count, l.open_leads_count, l.leads_without_next_step_count
    from mine as m
    cross join leads as l
$$;

reset role;
