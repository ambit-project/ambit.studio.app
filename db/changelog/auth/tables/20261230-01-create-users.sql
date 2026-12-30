--liquibase formatted sql

--changeset studio:20261230-01-create-users splitStatements:false stripComments:false
--comment: People, their roles, what the roles allow, sessions and attempts to sign in.
set local role auth_owner;

create table auth.users (
    id                   uuid         primary key default uuidv7(),
    login                varchar(100) not null,
    name                 varchar(200) not null,
    password_hash        text         not null,
    must_change_password boolean      not null,
    is_active            boolean      not null default true,
    created_at           timestamptz  not null default now(),
    constraint ck_users_login check (login <> '' and login !~ '\s'),
    constraint ck_users_name check (name = btrim(name) and name <> '')
);
create unique index ux_users_login on auth.users (lower(login));
comment on column auth.users.must_change_password is
    'The password was given by an administrator. Until it changes, the person has no permission at all.';

create table auth.role_permissions (
    role       varchar(50) not null,
    permission varchar(50) not null,
    primary key (role, permission)
);
comment on table auth.role_permissions is
    'What each role allows. Procedures and screens ask for a permission, never for a role.';

insert into auth.role_permissions (role, permission) values
    ('admin', 'accounts.manage'),
    ('sales', 'crm.view'),
    ('sales', 'companies.manage'),
    ('sales', 'leads.manage'),
    ('sales_manager', 'crm.view'),
    ('sales_manager', 'companies.manage'),
    ('sales_manager', 'leads.manage'),
    ('sales_manager', 'leads.all'),
    ('sales_manager', 'delivery.view'),
    ('delivery', 'delivery.view'),
    ('delivery', 'projects.manage');

create table auth.user_roles (
    user_id uuid        not null references auth.users (id),
    role    varchar(50) not null,
    primary key (user_id, role),
    constraint ck_user_roles_role check (role in ('admin', 'sales', 'sales_manager', 'delivery'))
);

create table auth.sessions (
    token_hash   bytea       primary key,
    user_id      uuid        not null references auth.users (id),
    created_at   timestamptz not null default now(),
    last_used_at timestamptz not null default now(),
    ended_at     timestamptz,
    constraint ck_sessions_token_hash check (length(token_hash) = 32)
);
comment on column auth.sessions.token_hash is 'SHA-256 of the token. The token itself is only in the cookie of the browser.';
create index ix_sessions_open on auth.sessions (user_id) where ended_at is null;
create index ix_sessions_user on auth.sessions (user_id, created_at desc);

create table auth.sign_in_attempts (
    id           bigint       generated always as identity primary key,
    login        varchar(100) not null,
    address      inet,
    succeeded    boolean      not null,
    attempted_at timestamptz  not null default now()
);
comment on table auth.sign_in_attempts is
    'Apart from the users on purpose: signing in must not change the version of an account that somebody is editing.';
create index ix_sign_in_attempts_login on auth.sign_in_attempts (lower(login), attempted_at desc);
create index ix_sign_in_attempts_time on auth.sign_in_attempts (attempted_at);

reset role;

--rollback drop table auth.sign_in_attempts;
--rollback drop table auth.sessions;
--rollback drop table auth.user_roles;
--rollback drop table auth.role_permissions;
--rollback drop table auth.users;
