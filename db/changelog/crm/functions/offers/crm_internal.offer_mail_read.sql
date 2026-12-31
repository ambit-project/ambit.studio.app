--liquibase formatted sql

--changeset studio:function-crm-internal-offer-mail-read runOnChange:true splitStatements:false stripComments:false
--comment: For the worker. Nothing when the mail is not needed any more: the offer is a draft again, or the client got it in another way.
--comment: Between the click and the worker much time may pass, so it also says why the mail should not go now.
set local role app_owner;

-- The earlier one returned other columns.
drop function if exists crm_internal.offer_mail_read(uuid);

create or replace function crm_internal.offer_mail_read(p_mail_id uuid)
    returns table (document_id uuid, number text, recipient text, subject text, body text, is_sent boolean, obstacle text)
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    select m.document_id, d.content ->> 'number', m.recipient::text, m.subject::text, m.body::text, m.sent_at is not null,
           case when m.withdrawn_at is not null then 'lead_closed'
                when (d.content ->> 'valid_until')::date < crm.today() then 'out_of_date' end
    from crm.offer_mails as m
    join crm.offer_documents as d on d.id = m.document_id
    where m.id = p_mail_id
      and not exists (
          select from crm.offer_mails as other
          where other.document_id = m.document_id and other.id <> m.id and other.sent_at is not null)
$$;

grant execute on function crm_internal.offer_mail_read to app;

reset role;
