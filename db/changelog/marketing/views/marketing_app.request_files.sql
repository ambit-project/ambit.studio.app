--liquibase formatted sql

--changeset studio:view-marketing-app-request-files runOnChange:true splitStatements:false stripComments:false
--comment: Files of a request, without the key of the storage. The gateway gives their content.
set local role app_owner;

create or replace view marketing_app.request_files as
select f.id, f.request_id, f.name, f.content_type, f.size, f.added_by, p.name as added_by_name, f.created_at
from marketing.request_files as f
left join auth_internal.people as p on p.id = f.added_by;
comment on view marketing_app.request_files is 'Files that marketing added to requests: PNG, JPEG or PDF. Filter by requestId.
    This gives only the names and sizes in bytes. The content has its own address.';

reset role;
