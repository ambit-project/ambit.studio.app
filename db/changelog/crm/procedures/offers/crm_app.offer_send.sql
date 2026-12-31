--liquibase formatted sql

--changeset studio:procedure-crm-app-offer-send runOnChange:true splitStatements:false stripComments:false
--comment: Orders a mail with the PDF. The offer is sent when the mail server has taken it, so its version stays as it was.
set local role app_owner;

create or replace procedure crm_app.offer_send(
    p_id uuid, p_recipient text, p_subject text, p_body text, p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('leads.manage');
    v_recipient text := crm.clean_email(crm.clean_text(p_recipient, 'recipient', 254, 'Enter an e-mail address.'), 'recipient');
    -- One line, whatever was pasted.
    v_subject text := crm.clean_text(regexp_replace(p_subject, '\s+', ' ', 'g'), 'subject', 200, 'Enter a subject.');
    v_body text := crm.clean_text(p_body, 'body', 5000, 'Write something to the client.');
    v_offer crm.offers := crm.open_offer_lock(p_id, p_row_version, 'approved');
    v_document_id uuid;
    v_mail_id uuid := uuidv7();
begin
    perform crm.offer_valid_check(v_offer);
    select d.id into v_document_id from crm.offer_documents as d where d.offer_id = p_id and d.drawn_at is not null;
    if not found then
        raise exception 'The PDF of this offer is not ready yet.' using errcode = 'U1956';
    end if;

    insert into crm.offer_mails (id, document_id, recipient, subject, body, created_by)
    values (v_mail_id, v_document_id, v_recipient, v_subject, v_body, v_actor_id);
    perform jobs.task_enqueue('offer_mail', v_mail_id);
end
$$;
comment on procedure crm_app.offer_send is 'Sends an approved offer with its PDF by e-mail to the client. The PDF has to be ready
    and validUntil cannot have passed. The mail goes out in the background, so status is first sending, and sent when the mail
    server has taken it. Then a new or contacted lead moves to the stage offer. When it fails, mailError of the offer says why,
    and it can be sent again.';

reset role;
