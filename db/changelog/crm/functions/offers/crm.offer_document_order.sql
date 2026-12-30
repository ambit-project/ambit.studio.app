--liquibase formatted sql

--changeset studio:function-crm-offer-document-order runOnChange:true splitStatements:false stripComments:false
--comment: Freezes what is printed and orders the PDF. The worker draws it after the commit.
set local role app_owner;

create or replace function crm.offer_document_order(p_offer crm.offers) returns void
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_id uuid := uuidv7();
    v_company_id uuid := (select l.company_id from crm.leads as l where l.id = p_offer.lead_id);
begin
    -- So that the logo is not deleted before this offer says that it uses it.
    perform from crm.companies as c where c.id = v_company_id for share;
    insert into crm.offer_documents (id, offer_id, content, logo_key)
    values (v_id, p_offer.id, crm.offer_content(p_offer.id),
            (select g.file_key from crm.company_logos as g where g.company_id = v_company_id));
    perform jobs.task_enqueue('offer_pdf', v_id);
end
$$;

reset role;
