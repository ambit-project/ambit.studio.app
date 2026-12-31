--liquibase formatted sql

--changeset studio:procedure-shop-app-order-create runOnChange:true splitStatements:false stripComments:false
--comment: A new order. It belongs to the person who adds it.
set local role app_owner;

create or replace procedure shop_app.order_create(
    p_customer_name text, p_net_price numeric, out p_id uuid, p_currency_code text default 'PLN')
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('shop.manage');
    v_customer_name text := nullif(btrim(p_customer_name), '');
begin
    if v_customer_name is null or length(v_customer_name) > 200 then
        raise exception 'Enter a customer, with at most 200 characters.' using errcode = 'U1001', column = 'customer_name';
    end if;
    if p_net_price is null or p_net_price not between 0.01 and 999999999999 then
        raise exception 'Enter a price from 0.01 to 999 999 999 999.' using errcode = 'U1002', column = 'net_price';
    end if;
    if p_currency_code is null or p_currency_code not in ('PLN', 'EUR', 'USD') then
        raise exception 'Choose PLN, EUR or USD.' using errcode = 'U1003', column = 'currency_code';
    end if;

    -- Not from RETURNING, which on a table with row-level security also asks whether the new row is visible.
    p_id := uuidv7();
    insert into shop.orders (id, customer_name, owner_id, net_price, currency_code)
    values (p_id, v_customer_name, v_actor_id, p_net_price, p_currency_code);
end
$$;
comment on procedure shop_app.order_create is 'Adds an order that belongs to the person who sends it. netPrice is without VAT and above
    zero, in PLN, EUR or USD.';

reset role;
