--liquibase formatted sql

--changeset studio:procedure-billing-app-charge-restore runOnChange:true splitStatements:false stripComments:false
--comment: A skipped charge waits for an invoice again.
set local role app_owner;

create or replace procedure billing_app.charge_restore(p_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    perform auth_internal.require_permission('billing.manage');
    perform billing.charge_lock(p_id);
    delete from billing.skipped_charges where charge_id = p_id;
    if not found then
        raise exception 'This charge was not skipped.' using errcode = 'U1941';
    end if;
end
$$;
comment on procedure billing_app.charge_restore is 'Makes a skipped charge wait for an invoice again.';

reset role;
