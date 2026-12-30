--liquibase formatted sql

--changeset studio:20261230-01-create-tasks splitStatements:false stripComments:false
--comment: What has to be done in the background, and each attempt to do it. RabbitMQ only carries a task to the worker. Its state is
--comment: always here.
set local role app_owner;

create table jobs.task_kinds (
    code         varchar(40)  primary key,
    name         varchar(100) not null,
    queue        varchar(40)  not null,
    max_attempts integer      not null default 5,
    constraint ck_task_kinds_queue check (queue in ('studio.documents', 'studio.mail')),
    constraint ck_task_kinds_max_attempts check (max_attempts between 1 and 20)
);
comment on column jobs.task_kinds.queue is
    'A queue of RabbitMQ. Mail has its own, so a mail server that does not answer holds up no documents.';

create table jobs.tasks (
    id           uuid        primary key default uuidv7(),
    kind         varchar(40) not null references jobs.task_kinds (code),
    subject_id   uuid        not null,
    actor_id     uuid        not null,
    status       varchar(20) not null default 'waiting',
    attempts     integer     not null default 0,
    max_attempts integer     not null,
    due_at       timestamptz not null default now(),
    send_at      timestamptz not null default now(),
    created_at   timestamptz not null default now(),
    constraint ck_tasks_status check (status in ('waiting', 'published', 'running', 'done', 'failed')),
    constraint ck_tasks_attempts check (attempts between 0 and max_attempts)
);
comment on table jobs.tasks is
    'Written in the transaction that orders the work, so a task exists exactly when that was saved. Without a history of changes, because only the worker changes it.';
comment on column jobs.tasks.subject_id is 'What it is about, e.g. an offer. Without a foreign key, because it belongs to another area.';
comment on column jobs.tasks.actor_id is 'Who ordered it. A person from auth.users, which belongs to another area.';
comment on column jobs.tasks.status is
    'waiting: not given to RabbitMQ. published: RabbitMQ has it. running: the worker is doing it. failed: no attempts are left.';
comment on column jobs.tasks.due_at is 'Since when it has been waiting, or when the next attempt may start.';
comment on column jobs.tasks.send_at is
    'When it may be sent to RabbitMQ. Always a moment ahead of whoever has the task now, so one that got lost is sent again.';
create index ix_tasks_open on jobs.tasks (send_at) where status in ('waiting', 'published', 'running');

create table jobs.task_runs (
    id          uuid         primary key default uuidv7(),
    task_id     uuid         not null references jobs.tasks (id),
    attempt     integer      not null,
    started_at  timestamptz  not null default now(),
    finished_at timestamptz,
    error_code  varchar(50),
    error       varchar(300),
    constraint ux_task_runs_attempt unique (task_id, attempt),
    constraint ck_task_runs_error check ((error_code is null) = (error is null)),
    constraint ck_task_runs_failed check (error_code is null or finished_at is not null)
);
comment on table jobs.task_runs is 'One attempt. Finished without an error, it has done the task.';
comment on column jobs.task_runs.error is
    'A short text of our own. A message from another system could quote a document or an address.';
create unique index ux_task_runs_open on jobs.task_runs (task_id) where finished_at is null;

reset role;

--rollback drop table jobs.task_runs;
--rollback drop table jobs.tasks;
--rollback drop table jobs.task_kinds;
