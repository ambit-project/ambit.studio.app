--liquibase formatted sql

--changeset studio:procedure-billing-app-charge-skip runOnChange:true splitStatements:false stripComments:false
--comment: This will not be invoiced, e.g. because it was agreed so. The reason stays.
set local role app_owner;

create or replace procedure billing_app.charge_skip(p_id uuid, p_reason text)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('billing.manage');
    v_reason text := billing.clean_text(p_reason, 'reason', 300, 'Enter why it is skipped.');
begin
    perform billing.charge_lock(p_id);
    if not exists (select from billing.waiting_charges() as h where h.id = p_id) then
        raise exception 'This charge does not wait any more. It is on an invoice or was skipped.' using errcode = 'U1940';
    end if;
    insert into billing.skipped_charges (charge_id, reason, actor_id) values (p_id, v_reason, v_actor_id);
end
$$;
comment on procedure billing_app.charge_skip is 'Decides that a waiting charge will not be invoiced, with the reason. It can be
    restored later.';

reset role;
