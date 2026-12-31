--liquibase formatted sql

--changeset studio:view-shop-app-orders runOnChange:true splitStatements:false stripComments:false
--comment: Orders that the person may see. The policy of the table decides, so there is no condition here.
set local role app_owner;

create or replace view shop_app.orders as
select o.id, o.customer_name, o.owner_id, o.net_price, o.currency_code, o.status, o.shipped_at, o.created_at,
       o.xmin::text::bigint as row_version
from shop.orders as o;
comment on view shop_app.orders is 'Orders that the person may see. status is new or shipped, and shippedAt is empty until it is shipped.
    netPrice is without VAT. Do not add values in different currencies.';

reset role;
