--liquibase formatted sql

--changeset studio:procedure-crm-app-offer-reopen runOnChange:true splitStatements:false stripComments:false
--comment: Back to a draft, to correct it. Not after it was sent, because the client has it.
set local role app_owner;

create or replace procedure crm_app.offer_reopen(
    p_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('leads.manage');
begin
    perform crm.offer_document_forget(crm.open_offer_lock(p_id, p_row_version, 'approved'));
    p_row_version := crm.offer_move(p_id, 'draft');
end
$$;
comment on procedure crm_app.offer_reopen is 'Turns an approved offer back into a draft, to correct it. Its PDF is deleted, and
    approving makes a new one. An offer that was sent, or is being sent, cannot be opened again.';

reset role;
