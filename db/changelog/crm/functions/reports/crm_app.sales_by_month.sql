--liquibase formatted sql

--changeset studio:function-crm-app-sales-by-month runOnChange:true splitStatements:false stripComments:false
--comment: Sales of a year, month by month: the value of leads won in a month, in one currency. Row-level security works here
--comment: too, so a sales person gets their own sales and a manager those of the company.
set local role app_owner;

create or replace function crm_app.sales_by_month(p_year integer, p_currency text default 'PLN')
    returns table (
        month date, won_count bigint, won_value numeric, previous_value numeric, change numeric, change_percent numeric,
        year_to_date numeric, average_3_months numeric, is_finished boolean
    )
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    with asked as (
        select date_trunc('month', now() at time zone 'Europe/Warsaw') as this_month,
               greatest(2000, least(p_year, 2100)) as year
    ), sold as (
        select date_trunc('month', l.closed_at at time zone 'Europe/Warsaw') as month,
               count(*) as won_count,
               sum(l.estimated_value) as won_value
        from asked as q
        join crm.leads as l
          -- The column stays as it is and the limits are converted, so the index on closed_at can be used.
          on l.closed_at >= make_date(q.year - 1, 11, 1)::timestamp at time zone 'Europe/Warsaw'
         and l.closed_at < make_date(q.year + 1, 1, 1)::timestamp at time zone 'Europe/Warsaw'
        where l.stage = 'won' and l.currency_code = p_currency
        group by 1
    ), months as (
        -- A month without sales has a zero. Without the calendar, lag() would compare March with January. It starts in
        -- November, because the average of January needs two months before it.
        select m.month, m.month < q.this_month as is_finished,
               coalesce(s.won_count, 0) as won_count, coalesce(s.won_value, 0) as won_value
        from asked as q
        cross join lateral generate_series(
            make_date(q.year - 1, 11, 1)::timestamp,
            least(make_date(q.year, 12, 1)::timestamp, q.this_month),
            interval '1 month'
        ) as m (month)
        left join sold as s on s.month = m.month
    ), compared as (
        select m.*,
               lag(m.won_value) over by_month as previous_value,
               -- Each year is a partition, so the sum starts again in January.
               sum(m.won_value) over (partition by extract(year from m.month) order by m.month) as year_to_date,
               avg(m.won_value) over (by_month rows between 2 preceding and current row) as average_3_months
        from months as m
        window by_month as (order by m.month)
    )
    select c.month::date, c.won_count, c.won_value, c.previous_value,
           c.won_value - c.previous_value,
           -- After a month without sales there is no percentage.
           round((c.won_value - c.previous_value) * 100 / nullif(c.previous_value, 0), 1),
           c.year_to_date, round(c.average_3_months, 2), c.is_finished
    from compared as c
    join asked as q on extract(year from c.month) = q.year
    order by c.month
$$;
comment on function crm_app.sales_by_month is '@tool Value of won leads in a year, month by month, in one currency. A sales person gets
    their own sales and a manager those of the whole company. There is no split by person: take won leads for that.';

reset role;
