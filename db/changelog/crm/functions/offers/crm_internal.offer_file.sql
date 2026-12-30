--liquibase formatted sql

--changeset studio:function-crm-internal-offer-file runOnChange:true splitStatements:false stripComments:false
--comment: Which file belongs to an offer. Nothing when the PDF is not ready, or when the person may not see the offer: the policy of the
--comment: table decides also here.
set local role app_owner;

create or replace function crm_internal.offer_file(p_offer_id uuid) returns table (document_id uuid, number text)
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    select d.id, o.number::text
    from crm.offers as o
    join crm.offer_documents as d on d.offer_id = o.id
    where o.id = p_offer_id and d.drawn_at is not null
$$;

grant execute on function crm_internal.offer_file to app;

reset role;
