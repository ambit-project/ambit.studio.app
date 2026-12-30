--liquibase formatted sql

--changeset studio:function-delivery-billing-period runOnChange:true splitStatements:false stripComments:false
--comment: How long one payment lasts. Null for what is paid for once.
set local role delivery_owner;

create or replace function delivery.billing_period(p_billing text) returns interval
    language sql
    immutable
    set search_path = pg_catalog, pg_temp
as $$
    select case p_billing when 'monthly' then interval '1 month' when 'yearly' then interval '1 year' end
$$;

reset role;
