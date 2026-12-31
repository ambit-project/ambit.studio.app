--liquibase formatted sql

--changeset studio:procedure-crm-internal-offer-mail-sent runOnChange:true splitStatements:false stripComments:false
--comment: After the mail has gone, its offer is sent, on behalf of the person who clicked. When that person does not see the lead any
--comment: more, nothing happens here, and crm.offer_lock does it with the next change of the offer.
set local role app_owner;

create or replace procedure crm_internal.offer_mail_sent(p_mail_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_offer_id uuid;
    v_sent_at timestamptz;
    v_offer crm.offers;
begin
    select d.offer_id, m.sent_at into v_offer_id, v_sent_at
    from crm.offer_mails as m
    join crm.offer_documents as d on d.id = m.document_id
    where m.id = p_mail_id and m.sent_at is not null;

    -- The lead first, as everywhere.
    perform from crm.leads as l where l.id = (select o.lead_id from crm.offers as o where o.id = v_offer_id) for update;
    select o.* into v_offer from crm.offers as o where o.id = v_offer_id for update;
    if v_offer.status = 'approved' then
        perform crm.offer_sent(v_offer, v_sent_at);
    end if;
end
$$;

grant execute on procedure crm_internal.offer_mail_sent to app;

reset role;
