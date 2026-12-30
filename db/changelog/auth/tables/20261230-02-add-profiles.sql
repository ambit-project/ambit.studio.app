--liquibase formatted sql

--changeset studio:20261230-02-add-profiles splitStatements:false stripComments:false
--comment: Where people sign in from, and their pictures.
set local role auth_owner;

alter table auth.sessions
    add column id uuid not null default uuidv7(),
    add column address inet,
    add column browser varchar(400),
    add constraint ux_sessions_id unique (id);
comment on column auth.sessions.id is 'What a screen may know about a session. Never the hash, which a service would take for a key.';
comment on column auth.sessions.browser is 'What the browser says about itself, so only a hint.';

alter table auth.sign_in_attempts
    add column user_id uuid references auth.users (id),
    add column browser varchar(400);
comment on column auth.sign_in_attempts.user_id is
    'Whose login it was then, because a login may change and go to somebody else. Null when nobody had it.';
update auth.sign_in_attempts as a set user_id = u.id from auth.users as u where lower(u.login) = lower(a.login);
create index ix_sign_in_attempts_user on auth.sign_in_attempts (user_id, id desc) where user_id is not null;

create table auth.avatars (
    user_id    uuid        primary key references auth.users (id),
    file_key   uuid        not null,
    changed_at timestamptz not null default now()
);
comment on table auth.avatars is
    'Apart from the users on purpose: a new picture must not change the version of an account that somebody is editing.';
comment on column auth.avatars.file_key is 'Name of the file in the storage. A new picture always gets a new one.';

reset role;

--rollback drop table auth.avatars;
--rollback alter table auth.sign_in_attempts drop column user_id, drop column browser;
--rollback alter table auth.sessions drop column id, drop column address, drop column browser;
