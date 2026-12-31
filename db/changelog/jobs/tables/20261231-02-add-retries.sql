--liquibase formatted sql

--changeset studio:20261231-02-add-retries splitStatements:false stripComments:false
--comment: A person may let the worker try a failed task again.
set local role app_owner;

alter table jobs.tasks
    add column retried_at timestamptz,
    add column retried_by uuid,
    add constraint ck_tasks_retried check ((retried_at is null) = (retried_by is null));
comment on table jobs.tasks is
    'Written in the transaction that orders the work, so a task exists exactly when that was saved. Without a history of changes, because the worker makes them. The only change of a person, another try, is in retried_at and retried_by.';

create index ix_tasks_kind on jobs.tasks (kind, status);
create index ix_tasks_failed on jobs.tasks (id) where status = 'failed';

reset role;

--rollback drop index jobs.ix_tasks_failed;
--rollback drop index jobs.ix_tasks_kind;
--rollback alter table jobs.tasks drop column retried_at, drop column retried_by;
