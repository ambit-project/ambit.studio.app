--liquibase formatted sql

--changeset studio:procedure-billing-app-client-payment-days-set runOnChange:true splitStatements:false stripComments:false
--comment: How long this client has to pay. Only for invoices issued from now on.
set local role app_owner;

create or replace procedure billing_app.client_payment_days_set(p_client_id uuid, p_payment_days integer)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    perform auth_internal.require_permission('billing.manage');
    if not exists (select from billing.clients as c where c.id = p_client_id) then
        raise exception 'This client does not exist.' using errcode = 'U1424';
    end if;
    if p_payment_days is null or p_payment_days not between 0 and 120 then
        raise exception 'Enter from 0 to 120 days.' using errcode = 'U1077', column = 'payment_days';
    end if;
    insert into billing.client_terms as t (client_id, payment_days)
    values (p_client_id, p_payment_days)
    on conflict (client_id) do update set payment_days = excluded.payment_days
    where t.payment_days <> excluded.payment_days;
end
$$;
comment on procedure billing_app.client_payment_days_set is 'Sets how many days a client has to pay, from 0 to 120. It counts for
    invoices issued from now on, and the issued ones keep their day.';

reset role;
