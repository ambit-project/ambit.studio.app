--liquibase formatted sql

--changeset studio:procedure-billing-app-draft-delete runOnChange:true splitStatements:false stripComments:false
--comment: With all lines. Their charges wait for an invoice again.
set local role app_owner;

create or replace procedure billing_app.draft_delete(p_id uuid, p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    perform auth_internal.require_permission('billing.manage');
    perform billing.draft_lock(p_id, p_row_version);
    delete from billing.invoices where id = p_id;
end
$$;
comment on procedure billing_app.draft_delete is 'Deletes a draft of an invoice or of a correction with all its lines. The charges
    from it wait for an invoice again. An issued invoice cannot be deleted.';

reset role;
