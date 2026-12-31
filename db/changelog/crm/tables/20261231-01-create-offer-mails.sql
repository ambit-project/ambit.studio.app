--liquibase formatted sql

--changeset studio:20261231-01-create-offer-mails splitStatements:false stripComments:false
--comment: Mails with offers, as the person has written them. Without a history, because a mail is never changed: only the worker
--comment: writes down that it has gone.
set local role app_owner;

create table crm.offer_mails (
    id          uuid          primary key default uuidv7(),
    document_id uuid          not null references crm.offer_documents (id) on delete cascade,
    recipient   varchar(254)  not null,
    subject     varchar(200)  not null,
    body        varchar(5000) not null,
    created_at  timestamptz   not null default now(),
    created_by  uuid          not null,
    sent_at     timestamptz
);
comment on table crm.offer_mails is
    'Without row-level security, because a mail that has gone is written down also when the lead has got another owner. People get to it only through the offer.';
comment on column crm.offer_mails.document_id is 'What is attached. When the offer is a draft again, mails that did not go are not needed.';
comment on column crm.offer_mails.sent_at is
    'When the mail server took it. The offer counts as sent from this moment, even if its own status is written later.';
create index ix_offer_mails_document on crm.offer_mails (document_id, id);
create unique index ux_offer_mails_one_sent on crm.offer_mails (document_id) where sent_at is not null;

reset role;

--rollback drop table crm.offer_mails;
