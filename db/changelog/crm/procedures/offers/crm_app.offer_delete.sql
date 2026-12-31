--liquibase formatted sql

--changeset studio:procedure-crm-app-offer-delete runOnChange:true splitStatements:false stripComments:false
--comment: Only a draft. Nobody outside has seen it.
set local role app_owner;

create or replace procedure crm_app.offer_delete(
    p_id uuid, p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('leads.manage');
begin
    perform crm.open_offer_lock(p_id, p_row_version, 'draft');
    delete from crm.offers where id = p_id;
end
$$;
comment on procedure crm_app.offer_delete is 'Deletes a draft with its lines for good. Its number is not used again. An offer that
    was approved cannot be deleted.';

reset role;
