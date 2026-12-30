--liquibase formatted sql

--changeset studio:20261230-07-create-offer-documents splitStatements:false stripComments:false
--comment: Logos of companies and the PDF of offers. The files are in the storage, and here is which of them are valid. Both tables
--comment: stay without a history: a logo is replaced by another row, and only the worker completes a document.
set local role app_owner;

create table crm.company_logos (
    company_id uuid        primary key references crm.companies (id),
    file_key   uuid        not null constraint ux_company_logos_file_key unique,
    added_at   timestamptz not null default now(),
    added_by   uuid        not null
);
comment on table crm.company_logos is
    'Apart from the company, so a new logo does not change the version that somebody has open in a form.';

create table crm.offer_documents (
    id         uuid        primary key default uuidv7(),
    offer_id   uuid        not null constraint ux_offer_documents_offer unique references crm.offers (id),
    content    jsonb       not null,
    logo_key   uuid,
    created_at timestamptz not null default now(),
    drawn_at   timestamptz,
    size       integer,
    sha256     bytea,
    constraint ck_offer_documents_drawn check ((drawn_at is null) = (size is null) and (drawn_at is null) = (sha256 is null)),
    constraint ck_offer_documents_sha256 check (length(sha256) = 32)
);
comment on table crm.offer_documents is
    'Without row-level security, because the worker draws it also when the lead has got another owner. People get to it only through the offer.';
comment on column crm.offer_documents.id is 'Also the name of the file.';
comment on column crm.offer_documents.content is 'Everything that is printed, as it was at the moment of approving.';
comment on column crm.offer_documents.logo_key is 'The logo from that moment. Its file stays as long as this row.';
create index ix_offer_documents_logo on crm.offer_documents (logo_key) where logo_key is not null;

reset role;

--rollback drop table crm.offer_documents;
--rollback drop table crm.company_logos;
