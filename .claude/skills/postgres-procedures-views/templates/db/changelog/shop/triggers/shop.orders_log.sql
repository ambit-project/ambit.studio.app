--liquibase formatted sql

--changeset studio:trigger-shop-orders-log runOnChange:true splitStatements:false stripComments:false
--comment: The history of orders.
set local role app_owner;

create or replace trigger orders_log
    after insert or update or delete on shop.orders
    for each row execute function audit.log_change('id', 'created_at');

reset role;
