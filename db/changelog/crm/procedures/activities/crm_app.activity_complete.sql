--liquibase formatted sql

--changeset studio:procedure-crm-app-activity-complete runOnChange:true splitStatements:false stripComments:false
--comment: Marks it as done, now.
set local role crm_owner;

create or replace procedure crm_app.activity_complete(p_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    perform auth_internal.require_permission('leads.manage');
    perform crm.open_activity_lock(p_id, p_row_version);
    update crm.activities set done_at = now() where id = p_id;
    select a.xmin::text::bigint into p_row_version from crm.activities as a where a.id = p_id;
end
$$;

reset role;
