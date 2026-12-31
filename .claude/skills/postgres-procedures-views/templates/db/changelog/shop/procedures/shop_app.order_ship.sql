--liquibase formatted sql

--changeset studio:procedure-shop-app-order-ship runOnChange:true splitStatements:false stripComments:false
--comment: The order has left. This happens once.
set local role app_owner;

create or replace procedure shop_app.order_ship(p_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_order shop.orders;
begin
    perform auth_internal.require_permission('shop.manage');
    v_order := shop.order_lock(p_id, p_row_version);
    if v_order.status <> 'new' then
        raise exception 'This order has already been shipped.' using errcode = 'U1910';
    end if;

    update shop.orders set status = 'shipped', shipped_at = now() where id = p_id;
    select o.xmin::text::bigint into p_row_version from shop.orders as o where o.id = p_id;
end
$$;
comment on procedure shop_app.order_ship is 'Marks a new order as shipped now. This happens once and cannot be undone.';

reset role;
