--liquibase formatted sql

--changeset studio:procedure-billing-app-payment-withdraw runOnChange:true splitStatements:false stripComments:false
--comment: For a mistake. The payment stays visible with the reason, and covers nothing any more.
set local role app_owner;

create or replace procedure billing_app.payment_withdraw(p_id uuid, p_reason text, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('billing.manage');
    v_reason text := billing.clean_text(p_reason, 'reason', 300, 'Enter why it is withdrawn.');
    v_row_version bigint;
begin
    select t.xmin::text::bigint into v_row_version from billing.payments as t where t.id = p_id for update;
    if not found then
        raise exception 'This payment does not exist.' using errcode = 'U1425';
    end if;
    if exists (select from billing.payments as t where t.id = p_id and t.withdrawn_at is not null) then
        raise exception 'This payment is already withdrawn.' using errcode = 'U1942';
    end if;
    if v_row_version is distinct from p_row_version then
        raise exception 'Someone changed this payment in the meantime. Reload it and try again.' using errcode = 'U1901';
    end if;

    update billing.payments set withdrawn_at = now(), withdrawn_reason = v_reason where id = p_id;
    select t.xmin::text::bigint into p_row_version from billing.payments as t where t.id = p_id;
end
$$;
comment on procedure billing_app.payment_withdraw is 'Takes back a payment that was written down by mistake, with the reason. It
    stays on the list as withdrawn and covers no invoice any more, so some of them may be unpaid again. It cannot be undone, and
    it moves no money.';

reset role;
