--liquibase formatted sql

--changeset studio:function-delivery-feed-charges-take runOnChange:true splitStatements:false stripComments:false
--comment: Gives billing what clients have to pay for. It is taken only when the transaction of billing succeeds, and another copy of
--comment: the service takes other rows.
set local role delivery_owner;

create or replace function delivery_feed.charges_take(p_limit integer)
    returns table (
        id uuid, client_id uuid, service_id uuid, project_code text, name text, domain_name text, net_price numeric,
        currency_code text, period_from date, period_to date, charged_at timestamptz)
    language sql
    volatile
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    update delivery.charges as c
    set taken_at = now()
    from delivery.project_services as s
    join delivery.projects as p on p.id = s.project_id
    where s.id = c.service_id
      and c.id in (
          select w.id from delivery.charges as w
          where w.taken_at is null
          order by w.created_at, w.id
          limit p_limit
          for update skip locked
      )
    returning c.id, p.client_id, c.service_id, p.code::text, c.name::text, c.domain_name::text, c.net_price, c.currency_code::text,
              lower(c.period), upper(c.period), c.created_at
$$;

grant execute on function delivery_feed.charges_take to studio_billing;

reset role;
