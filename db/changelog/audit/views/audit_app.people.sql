--liquibase formatted sql

--changeset studio:view-audit-app-people runOnChange:true splitStatements:false stripComments:false
--comment: Names for the ids in the history, also of people who no longer work here.
set local role app_owner;

create or replace view audit_app.people as
select p.id, p.name
from auth_internal.people as p
where (select auth_internal.has_permission('audit.view'));
comment on view audit_app.people is 'Names of all people who have an account, also of those who no longer work here, for the
    filter actorId. Only for those who may see the history. Others get an empty list.';

reset role;
