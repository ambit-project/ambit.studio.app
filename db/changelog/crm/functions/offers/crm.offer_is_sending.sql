--liquibase formatted sql

--changeset studio:function-crm-offer-is-sending runOnChange:true splitStatements:false stripComments:false
--comment: Whether the worker still has a mail with this offer to send. One that was given up does not count, so it can be sent again.
set local role app_owner;

create or replace function crm.offer_is_sending(p_offer_id uuid) returns boolean
    language sql
    stable
    set search_path = pg_catalog, pg_temp
as $$
    select exists (
        select from crm.offer_mails as m
        join crm.offer_documents as d on d.id = m.document_id
        where d.offer_id = p_offer_id and m.sent_at is null and jobs.task_error('offer_mail', m.id) is null
    )
$$;

reset role;
