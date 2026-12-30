--liquibase formatted sql

--changeset studio:function-crm-offer-document-forget runOnChange:true splitStatements:false stripComments:false
--comment: The document of an offer that goes back to a draft. When the worker is still drawing it, the file comes later, and then
--comment: crm_internal.offer_document_drawn orders to delete it.
set local role app_owner;

create or replace function crm.offer_document_forget(p_offer crm.offers) returns void
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_document crm.offer_documents;
begin
    perform from crm.companies as c where c.id = (select l.company_id from crm.leads as l where l.id = p_offer.lead_id) for update;
    delete from crm.offer_documents as d where d.offer_id = p_offer.id returning d.* into v_document;
    if found then
        perform jobs.task_enqueue('offer_file_delete', v_document.id);
        perform crm.logo_forget(v_document.logo_key);
    end if;
end
$$;

reset role;
