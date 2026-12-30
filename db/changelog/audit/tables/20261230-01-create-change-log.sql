--liquibase formatted sql

--changeset studio:20261230-01-create-change-log splitStatements:false stripComments:false
--comment: Who changed what, from which value to which. Filled only by triggers.
set local role audit_owner;

create table audit.change_log (
    id           bigint      generated always as identity primary key,
    table_schema text        not null,
    table_name   text        not null,
    row_id       uuid        not null,
    before       jsonb       not null,
    after        jsonb       not null,
    actor_id     uuid        not null,
    changed_at   timestamptz not null default now(),
    constraint ck_change_log_changed check (before <> after)
);
comment on column audit.change_log.before is 'Only the columns that changed. Empty when the row was created.';
comment on column audit.change_log.after is 'Only the columns that changed. Empty when the row was deleted.';
create index ix_change_log_row on audit.change_log (table_schema, table_name, row_id, changed_at);
create index ix_change_log_time on audit.change_log (changed_at desc, id desc);

reset role;

--rollback drop table audit.change_log;
