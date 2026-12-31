--liquibase formatted sql

--changeset studio:20261231-01-create-requests splitStatements:false stripComments:false
--comment: What sales orders from marketing: a campaign or one post.
set local role app_owner;

create table marketing.requests (
    id          uuid         primary key default uuidv7(),
    kind        varchar(20)  not null,
    channel     varchar(20),
    title       varchar(200) not null,
    description varchar(4000),
    due_on      date         not null,
    status      varchar(20)  not null default 'new',
    ordered_by  uuid         not null,
    assignee_id uuid,
    result      varchar(10000),
    created_at  timestamptz  not null default now(),
    closed_at   timestamptz,
    constraint ck_requests_kind check (kind in ('campaign', 'social_post')),
    constraint ck_requests_channel check (
        channel in ('linkedin', 'facebook', 'instagram', 'other') and (kind = 'social_post') = (channel is not null)
    ),
    constraint ck_requests_title check (title = btrim(title) and title <> ''),
    constraint ck_requests_status check (status in ('new', 'in_progress', 'in_review', 'done', 'cancelled')),
    constraint ck_requests_assignee check (
        case status when 'new' then assignee_id is null when 'cancelled' then true else assignee_id is not null end
    ),
    constraint ck_requests_result check (status not in ('in_review', 'done') or result is not null),
    constraint ck_requests_closed check ((status in ('done', 'cancelled')) = (closed_at is not null))
);
comment on column marketing.requests.channel is 'Where a post goes. A campaign has none.';
comment on column marketing.requests.ordered_by is 'A person from auth.users, without a foreign key, because it is another area.';
comment on column marketing.requests.assignee_id is 'Who works on it, from auth.users. Null until somebody takes it.';
comment on column marketing.requests.result is 'The text of the post, or what the campaign is, with links.';
create index ix_requests_due on marketing.requests (due_on, id);
create index ix_requests_ordered on marketing.requests (ordered_by, due_on, id);
create index ix_requests_assignee on marketing.requests (assignee_id, due_on, id);

create table marketing.request_status_history (
    id          bigint        generated always as identity primary key,
    request_id  uuid          not null references marketing.requests (id),
    from_status varchar(20),
    to_status   varchar(20)   not null,
    actor_id    uuid          not null,
    comment     varchar(2000),
    changed_at  timestamptz   not null default now()
);
comment on column marketing.request_status_history.from_status is
    'Null when the request was created. The same as to_status when another person took over the work.';
comment on column marketing.request_status_history.comment is 'What to improve, when the work was returned.';
create index ix_request_status_history_request on marketing.request_status_history (request_id, id);

reset role;

--rollback drop table marketing.request_status_history;
--rollback drop table marketing.requests;
