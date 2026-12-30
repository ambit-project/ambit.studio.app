--liquibase formatted sql

--changeset studio:procedure-crm-internal-offer-document-drawn runOnChange:true splitStatements:false stripComments:false
--comment: The file is in the storage. When the offer has become a draft in the meantime, nobody needs the file, so it is deleted.
set local role app_owner;

create or replace procedure crm_internal.offer_document_drawn(p_document_id uuid, p_size integer, p_sha256 bytea)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    update crm.offer_documents as d set drawn_at = now(), size = p_size, sha256 = p_sha256 where d.id = p_document_id;
    if not found then
        perform jobs.task_enqueue('offer_file_delete', p_document_id);
    end if;
end
$$;

grant execute on procedure crm_internal.offer_document_drawn to app;

reset role;
