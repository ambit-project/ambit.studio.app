--liquibase formatted sql

--changeset studio:function-crm-offer-mails-withdraw runOnChange:true splitStatements:false stripComments:false
--comment: Mails of a lead that is being closed. Also those that were given up, because an administrator may try them again.
set local role app_owner;

create or replace function crm.offer_mails_withdraw(p_lead_id uuid) returns void
    language sql
    volatile
    set search_path = pg_catalog, pg_temp
as $$
    update crm.offer_mails as m
    set withdrawn_at = now()
    from crm.offer_documents as d
    join crm.offers as o on o.id = d.offer_id
    where d.id = m.document_id and o.lead_id = p_lead_id and m.sent_at is null and m.withdrawn_at is null
$$;

reset role;
