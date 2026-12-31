--liquibase formatted sql

--changeset studio:view-marketing-app-request-links runOnChange:true splitStatements:false stripComments:false
--comment: Links to what came out of a request.
set local role app_owner;

create or replace view marketing_app.request_links as
select l.id, l.request_id, l.address, l.label, l.added_after_done, l.added_by, p.name as added_by_name, l.created_at
from marketing.request_links as l
left join auth_internal.people as p on p.id = l.added_by;
comment on view marketing_app.request_links is 'Links to what came out of requests, such as a published post. Filter by requestId.
    addedAfterDone is true when the link was added after the work was accepted, and only such a link can still be deleted from a
    request that is done.';

reset role;
