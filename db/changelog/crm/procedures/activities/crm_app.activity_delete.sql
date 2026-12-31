--liquibase formatted sql

--changeset studio:procedure-crm-app-activity-delete runOnChange:true splitStatements:false stripComments:false
--comment: Removes a plan that is not needed any more. The history keeps it.
set local role app_owner;

create or replace procedure crm_app.activity_delete(p_id uuid, p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    perform auth_internal.require_permission('leads.manage');
    perform crm.open_activity_lock(p_id, p_row_version);
    delete from crm.activities where id = p_id;
end
$$;
comment on procedure crm_app.activity_delete is 'Deletes a plan that is not needed any more. What is already done cannot be
    deleted.';

reset role;
