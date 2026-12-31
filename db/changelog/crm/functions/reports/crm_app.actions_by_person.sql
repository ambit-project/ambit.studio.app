--liquibase formatted sql

--changeset studio:function-crm-app-actions-by-person runOnChange:true splitStatements:false stripComments:false
--comment: The work of people in sales between two days, counted in Poland, next to the same time before. A sales person gets only
--comment: their own row: row-level security would also show what others did about their leads, and the numbers of others would be
--comment: too small. Who sells now is here also with zeros.
set local role app_owner;

create or replace function crm_app.actions_by_person(p_from date, p_to date)
    returns table (
        user_id uuid, user_name text, calls_count bigint, emails_count bigint, meetings_count bigint, total_count bigint,
        previous_count bigint, companies_count bigint
    )
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    with asked as (
        select p_from as first_day,
               least(p_to, p_from + 366) + 1 as end_day,
               case
                   -- Before a whole month is the whole month before it, though it may have fewer days.
                   when extract(day from p_from) = 1 and p_to + 1 = (p_from + interval '1 month')::date
                       then (p_from - interval '1 month')::date
                   else p_from - (least(p_to, p_from + 366) + 1 - p_from)
               end as previous_day
    ), counted as (
        select a.user_id,
               count(*) filter (where i.is_now and a.kind = 'call') as calls_count,
               count(*) filter (where i.is_now and a.kind = 'email') as emails_count,
               count(*) filter (where i.is_now and a.kind = 'meeting') as meetings_count,
               count(*) filter (where i.is_now) as total_count,
               count(*) filter (where not i.is_now) as previous_count,
               -- Twenty calls to twenty companies are not the same as twenty calls to one.
               count(distinct a.company_id) filter (where i.is_now) as companies_count
        from asked as q
        join crm.sales_actions as a
          on a.happened_at >= q.previous_day::timestamp at time zone 'Europe/Warsaw'
         and a.happened_at < q.end_day::timestamp at time zone 'Europe/Warsaw'
        cross join lateral (select a.happened_at >= q.first_day::timestamp at time zone 'Europe/Warsaw' as is_now) as i
        group by a.user_id
    )
    select p.id, p.name::text, coalesce(c.calls_count, 0), coalesce(c.emails_count, 0), coalesce(c.meetings_count, 0),
           coalesce(c.total_count, 0), coalesce(c.previous_count, 0), coalesce(c.companies_count, 0)
    from auth_internal.people as p
    left join counted as c on c.user_id = p.id
    where (p.id = auth_internal.actor_id() or auth_internal.has_permission('leads.all'))
      and (c.total_count > 0 or (p.is_active and exists (
          select 1 from auth_internal.people_permissions as pp
          where pp.user_id = p.id and pp.permission = 'leads.manage'
      )))
    order by coalesce(c.total_count, 0) desc, p.name, p.id
$$;
comment on function crm_app.actions_by_person is 'How many calls, e-mails and meetings each sales person made between from and to,
    counted in Poland and with both days included, at most a year at once. A manager gets everybody who sells now, also with
    zeros, and whoever did something in that time. A sales person gets only their own row. previousCount is for the same number of
    days before, or for the whole month before when a whole month is asked for. companiesCount says with how many different
    companies.';

reset role;
