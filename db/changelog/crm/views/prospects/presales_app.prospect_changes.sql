--liquibase formatted sql

--changeset studio:view-presales-app-prospect-changes runOnChange:true splitStatements:false stripComments:false
--comment: The history of a prospect.
set local role app_owner;

create or replace view presales_app.prospect_changes as
select h.id, h.row_id as prospect_id, h.before, h.after, h.actor_id, p.name as actor_name, h.changed_at, h.source
from audit.change_log as h
join crm.prospects as t on t.id = h.row_id
left join auth_internal.people as p on p.id = h.actor_id
where h.table_schema = 'crm' and h.table_name = 'prospects';
comment on view presales_app.prospect_changes is 'Who changed which fields of prospects. Filter by prospectId. before is empty for
    something added. source is agent when an agent did it on behalf of the person.';

reset role;
