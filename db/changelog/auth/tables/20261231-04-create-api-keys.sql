--liquibase formatted sql

--changeset studio:20261231-04-create-api-keys splitStatements:false stripComments:false
--comment: Keys for programs, such as a pipeline that loads the API again after a migration. Each can do one thing only.
set local role app_owner;

create table auth.api_keys (
    id           uuid         primary key default uuidv7(),
    name         varchar(100) not null,
    key_hash     bytea        not null,
    beginning    varchar(10)  not null,
    permission   varchar(50)  not null default 'contract.reload',
    created_by   uuid         not null references auth.users (id),
    created_at   timestamptz  not null default now(),
    valid_until  timestamptz  not null,
    last_used_at timestamptz,
    revoked_by   uuid         references auth.users (id),
    revoked_at   timestamptz,
    constraint ux_api_keys_key_hash unique (key_hash),
    constraint ck_api_keys_name check (name = btrim(name) and name <> ''),
    constraint ck_api_keys_key_hash check (length(key_hash) = 32),
    constraint ck_api_keys_beginning check (beginning ~ '^sk_[A-Za-z0-9_-]{4}$'),
    constraint ck_api_keys_permission check (permission in ('contract.reload')),
    constraint ck_api_keys_valid_until check (valid_until > created_at),
    constraint ck_api_keys_revoked check ((revoked_by is null) = (revoked_at is null))
);
comment on column auth.api_keys.key_hash is 'SHA-256 of the key. The key itself is shown once, when it is made.';
comment on column auth.api_keys.beginning is 'What a person recognizes the key by. Too short to help anybody guess the rest.';
comment on column auth.api_keys.permission is
    'What the key can do. Not one of auth.role_permissions, so a key never opens what is for people.';

insert into auth.role_permissions (role, permission) values
    ('admin', 'api_keys.manage');

reset role;

--rollback delete from auth.role_permissions where permission = 'api_keys.manage';
--rollback drop table auth.api_keys;
