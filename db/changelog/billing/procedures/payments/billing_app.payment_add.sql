--liquibase formatted sql

--changeset studio:procedure-billing-app-payment-add runOnChange:true splitStatements:false stripComments:false
--comment: Money from a client. Which invoices it covers comes out by itself: those that are due first.
set local role app_owner;

create or replace procedure billing_app.payment_add(
    p_client_id uuid, p_received_on date, p_amount numeric, p_currency_code text, out p_id uuid, p_title text default null)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('billing.manage');
    v_title text := billing.clean_text(p_title, 'title', 200);
begin
    if p_client_id is null then
        raise exception 'Choose a client.' using errcode = 'U1001', column = 'client_id';
    end if;
    if not exists (select from billing.clients as c where c.id = p_client_id) then
        raise exception 'This client does not exist.' using errcode = 'U1424', column = 'client_id';
    end if;
    if p_received_on is null or p_received_on > billing.today() then
        raise exception 'Enter the day when it came, today or earlier.' using errcode = 'U1075', column = 'received_on';
    end if;
    if p_amount is null or p_amount <= 0 or p_amount > 999999999999 or p_amount <> round(p_amount, 2) then
        raise exception 'Enter an amount above zero, with at most 2 decimal places.' using errcode = 'U1076', column = 'amount';
    end if;
    if p_currency_code is null or p_currency_code not in ('PLN', 'EUR', 'USD') then
        raise exception 'Choose PLN, EUR or USD.' using errcode = 'U1025', column = 'currency_code';
    end if;

    insert into billing.payments (client_id, received_on, amount, currency_code, title, created_by)
    values (p_client_id, p_received_on, p_amount, p_currency_code, v_title, v_actor_id)
    returning id into p_id;
end
$$;
comment on procedure billing_app.payment_add is 'Writes down money that came from a client. Nobody chooses the invoice: payments
    cover the invoices in the same currency that are due first, and the rest waits for the next one. receivedOn is today or
    earlier. It moves no money.';

reset role;
