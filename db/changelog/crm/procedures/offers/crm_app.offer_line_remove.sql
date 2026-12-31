--liquibase formatted sql

--changeset studio:procedure-crm-app-offer-line-remove runOnChange:true splitStatements:false stripComments:false
--comment: The version is the one of the offer.
set local role app_owner;

create or replace procedure crm_app.offer_line_remove(
    p_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('leads.manage');
    v_offer crm.offers := crm.open_offer_lock(crm.line_offer(p_id), p_row_version, 'draft');
begin
    delete from crm.offer_lines where id = p_id;
    p_row_version := crm.offer_recalculate(v_offer.id);
end
$$;
comment on procedure crm_app.offer_line_remove is 'Removes a line from a draft. id is the one of the line, and rowVersion the one
    of the offer. It is new after each change of a line.';

reset role;
