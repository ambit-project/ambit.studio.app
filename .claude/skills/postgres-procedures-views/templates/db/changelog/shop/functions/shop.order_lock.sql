--liquibase formatted sql

--changeset studio:function-shop-order-lock runOnChange:true splitStatements:false stripComments:false
--comment: The order as somebody has seen it. An order of another person does not exist for those who may not see it.
set local role app_owner;

create or replace function shop.order_lock(p_id uuid, p_row_version bigint) returns shop.orders
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_order shop.orders;
    v_row_version bigint;
begin
    -- xmin is the transaction that wrote this version of the row, so it changes with every update by itself. The lock holds
    -- until the end of the transaction, so nobody can change the row after this check.
    select o.xmin::text::bigint into v_row_version from shop.orders as o where o.id = p_id for update;
    if not found then
        raise exception 'This order does not exist.' using errcode = 'U1401';
    end if;
    if v_row_version is distinct from p_row_version then
        raise exception 'Someone changed this order in the meantime. Reload it and try again.' using errcode = 'U1901';
    end if;
    select o.* into v_order from shop.orders as o where o.id = p_id;
    return v_order;
end
$$;

reset role;
