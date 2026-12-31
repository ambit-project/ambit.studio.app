--liquibase formatted sql

--changeset studio:procedure-crm-app-offer-mark-sent runOnChange:true splitStatements:false stripComments:false
--comment: The client got it in another way, e.g. on paper.
set local role app_owner;

create or replace procedure crm_app.offer_mark_sent(
    p_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('leads.manage');
    v_offer crm.offers := crm.open_offer_lock(p_id, p_row_version, 'approved');
begin
    perform crm.offer_valid_check(v_offer);
    -- Mails that were given up. Nobody should try them again.
    delete from crm.offer_mails as m
    where m.document_id = (select d.id from crm.offer_documents as d where d.offer_id = p_id) and m.sent_at is null;
    p_row_version := crm.offer_sent(v_offer);
end
$$;
comment on procedure crm_app.offer_mark_sent is 'Marks an approved offer as sent when the client got it in another way, such as on
    paper. No mail goes out. A new or contacted lead moves to the stage offer. validUntil cannot have passed.';

reset role;
