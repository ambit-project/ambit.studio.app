--liquibase formatted sql

--changeset studio:function-crm-feed-client-changes-take runOnChange:true splitStatements:false stripComments:false
--comment: Gives delivery what has changed about clients. It is taken only when the transaction of delivery succeeds, and another
--comment: copy of the service takes other rows.
set local role crm_owner;

create or replace function crm_feed.client_changes_take(p_limit integer)
    returns table (client_id uuid, version integer, name text, is_active boolean)
    language sql
    volatile
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    update crm.client_changes as c
    set taken_at = now()
    where c.id in (
        -- SKIP LOCKED passes over the rows that another copy is just taking, instead of waiting for them.
        select w.id from crm.client_changes as w
        where w.consumer = 'delivery' and w.taken_at is null
        order by w.id
        limit p_limit
        for update skip locked
    )
    returning c.client_id, c.version, c.name::text, c.is_active
$$;

grant execute on function crm_feed.client_changes_take to studio_delivery;

reset role;
