--liquibase formatted sql

--changeset studio:procedure-crm-app-offer-approve runOnChange:true splitStatements:false stripComments:false
--comment: The offer is ready for the client, and its PDF is being drawn. This sends nothing.
set local role app_owner;

create or replace procedure crm_app.offer_approve(
    p_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('leads.manage');
    v_offer crm.offers := crm.open_offer_lock(p_id, p_row_version, 'draft');
begin
    if not exists (select from crm.offer_lines as l where l.offer_id = p_id) then
        raise exception 'Add a line first.' using errcode = 'U1952';
    end if;
    if v_offer.net <= 0 then
        raise exception 'There is nothing to pay for in this offer.' using errcode = 'U1953';
    end if;
    perform crm.offer_valid_check(v_offer);
    p_row_version := crm.offer_move(p_id, 'approved');
    perform crm.offer_document_order(v_offer);
end
$$;
comment on procedure crm_app.offer_approve is 'Makes a draft ready for the client and starts to prepare its PDF, with the data of
    the company and the logo as they are now. It sends nothing. The draft needs a line, a sum above zero and a validUntil that has
    not passed. pdfStatus of the offer says when the PDF is ready.';

reset role;
