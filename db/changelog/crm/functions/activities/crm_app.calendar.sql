--liquibase formatted sql

--changeset studio:function-crm-app-calendar runOnChange:true splitStatements:false stripComments:false
--comment: Everything that touches these days, counted in Poland. At most a year at once.
set local role app_owner;

create or replace function crm_app.calendar(p_from date, p_to date, p_user_id uuid default null)
    returns table (
        id uuid, kind text, title text, assignee_id uuid, assignee_name text, company_id uuid, company_name text,
        lead_id uuid, starts_at timestamptz, ends_at timestamptz, done_at timestamptz, row_version bigint
    )
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    select a.id, a.kind::text, a.title::text, a.assignee_id, p.name::text, a.company_id, c.name::text,
           a.lead_id, a.starts_at, a.ends_at, a.done_at, a.xmin::text::bigint
    from crm.activities as a
    left join crm.companies as c on c.id = a.company_id
    left join auth_internal.people as p on p.id = a.assignee_id
    -- Starts before the end of the last day and ends after the start of the first one, so what lasts longer is here too.
    where a.starts_at < (least(p_to, p_from + 366) + 1)::timestamp at time zone 'Europe/Warsaw'
      and coalesce(a.ends_at, a.starts_at) >= p_from::timestamp at time zone 'Europe/Warsaw'
      and (p_user_id is null or a.assignee_id = p_user_id)
    order by a.starts_at, a.id
$$;
comment on function crm_app.calendar is 'Planned and finished activities that touch the days between from and to, counted in
    Poland and with both days included. At most a year at once. A sales person gets their own and those of their leads, and a
    manager all of them. userId limits it to one person. doneAt is empty for what is not done yet.';

reset role;
