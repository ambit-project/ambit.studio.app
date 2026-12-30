--liquibase formatted sql

--changeset studio:function-crm-internal-offer-document-read runOnChange:true splitStatements:false stripComments:false
--comment: For the worker. Nothing when the offer is a draft again.
set local role app_owner;

create or replace function crm_internal.offer_document_read(p_document_id uuid)
    returns table (content text, logo_key uuid, created_at timestamptz)
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    select d.content::text, d.logo_key, d.created_at from crm.offer_documents as d where d.id = p_document_id
$$;

grant execute on function crm_internal.offer_document_read to app;

reset role;
