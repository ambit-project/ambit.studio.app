--liquibase formatted sql

--changeset studio:procedure-crm-internal-offer-mail-accepted runOnChange:true splitStatements:false stripComments:false
--comment: The mail server has the mail. Written at once and alone, without waiting for a lead that somebody has locked, because
--comment: after a failure here the client would get a second mail.
set local role app_owner;

create or replace procedure crm_internal.offer_mail_accepted(p_mail_id uuid)
    language sql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    update crm.offer_mails as m set sent_at = now() where m.id = p_mail_id and m.sent_at is null
$$;

grant execute on procedure crm_internal.offer_mail_accepted to app;

reset role;
