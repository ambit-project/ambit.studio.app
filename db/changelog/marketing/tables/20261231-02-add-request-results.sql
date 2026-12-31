--liquibase formatted sql

--changeset studio:20261231-02-add-request-results splitStatements:false stripComments:false
--comment: What came out of a request besides its text: files, and links to what was published.
set local role app_owner;

create table marketing.request_links (
    id               uuid          primary key default uuidv7(),
    request_id       uuid          not null references marketing.requests (id),
    address          varchar(2000) not null,
    label            varchar(200)  not null,
    added_after_done boolean       not null,
    added_by         uuid          not null,
    created_at       timestamptz   not null default now(),
    constraint ck_request_links_address check (address ~ '^https?://[^[:space:]/?#@\\"<>]+([/?#][^[:space:]\\"<>]*)?$'),
    constraint ck_request_links_label check (label = btrim(label) and label <> '')
);
comment on column marketing.request_links.added_after_done is
    'A post is often published only after it was accepted. Such a link can still be deleted, and the earlier ones cannot.';
comment on column marketing.request_links.added_by is 'A person from auth.users, without a foreign key, because it is another area.';
-- An address may be longer than an index takes.
create unique index ux_request_links_address on marketing.request_links (request_id, md5(address));

create table marketing.request_files (
    id           uuid         primary key default uuidv7(),
    request_id   uuid         not null references marketing.requests (id),
    file_key     uuid         not null constraint ux_request_files_file_key unique,
    name         varchar(200) not null,
    content_type varchar(50)  not null,
    size         integer      not null,
    added_by     uuid         not null,
    created_at   timestamptz  not null default now(),
    constraint ck_request_files_name check (name <> '' and name !~ '[[:cntrl:]/\\]'),
    constraint ck_request_files_content_type check (content_type in ('image/png', 'image/jpeg', 'application/pdf')),
    constraint ck_request_files_size check (size between 1 and 10 * 1024 * 1024)
);
comment on column marketing.request_files.file_key is 'The name of the file in the storage. People get only the id.';
comment on column marketing.request_files.content_type is 'What the file really is, by its beginning.';
create index ix_request_files_request on marketing.request_files (request_id, created_at);

reset role;

--rollback drop table marketing.request_files;
--rollback drop table marketing.request_links;
