--liquibase formatted sql

--changeset studio:20261231-06-create-personal-keys splitStatements:false stripComments:false
--comment: Keys with which an agent works on behalf of a person, and only through the address for agents.
set local role app_owner;

create table auth.personal_keys (
    id           uuid         primary key default uuidv7(),
    user_id      uuid         not null references auth.users (id),
    name         varchar(100) not null,
    key_hash     bytea        not null,
    beginning    varchar(10)  not null,
    is_read_only boolean      not null,
    created_at   timestamptz  not null default now(),
    valid_until  timestamptz  not null,
    last_used_at timestamptz,
    revoked_at   timestamptz,
    constraint ux_personal_keys_key_hash unique (key_hash),
    constraint ck_personal_keys_name check (name = btrim(name) and name <> ''),
    constraint ck_personal_keys_key_hash check (length(key_hash) = 32),
    constraint ck_personal_keys_beginning check (beginning ~ '^pat_[A-Za-z0-9_-]{4}$'),
    constraint ck_personal_keys_valid_until check (valid_until > created_at)
);
create index ix_personal_keys_user on auth.personal_keys (user_id);
comment on column auth.personal_keys.key_hash is 'SHA-256 of the key. The key itself is shown once, when it is made.';
comment on column auth.personal_keys.beginning is 'What a person recognizes the key by. Too short to help anybody guess the rest.';
comment on column auth.personal_keys.is_read_only is 'Then every transaction of the key is read only, so PostgreSQL refuses each change.';

reset role;

--rollback drop table auth.personal_keys;
