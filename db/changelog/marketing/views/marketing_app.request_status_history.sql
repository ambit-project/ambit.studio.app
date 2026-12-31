--liquibase formatted sql

--changeset studio:view-marketing-app-request-status-history runOnChange:true splitStatements:false stripComments:false
--comment: How a request went through its states, and what was to be improved.
set local role app_owner;

create or replace view marketing_app.request_status_history as
select h.id, h.request_id, h.from_status, h.to_status, h.actor_id, p.name as actor_name, h.comment, h.changed_at
from marketing.request_status_history as h
left join auth_internal.people as p on p.id = h.actor_id;
comment on view marketing_app.request_status_history is 'How requests went through their states, one row for each step. Filter by
    requestId. fromStatus is empty in the first step, and the same as toStatus when another person took over the work. comment
    says what to improve when the work was returned.';

reset role;
