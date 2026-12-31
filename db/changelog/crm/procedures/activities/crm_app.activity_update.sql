--liquibase formatted sql

--changeset studio:procedure-crm-app-activity-update runOnChange:true splitStatements:false stripComments:false
--comment: All fields together, as on the form. Without a person it stays with the same one.
set local role app_owner;

create or replace procedure crm_app.activity_update(
    p_id uuid, p_kind text, p_title text, p_starts_at timestamptz, inout p_row_version bigint,
    p_ends_at timestamptz default null, p_company_id uuid default null,
    p_lead_id uuid default null, p_assignee_id uuid default null)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('leads.manage');
    v_title text := crm.clean_text(p_title, 'title', 200, 'Enter a title.');
    v_activity crm.activities := crm.open_activity_lock(p_id, p_row_version);
    v_assignee_id uuid := coalesce(p_assignee_id, v_activity.assignee_id);
    v_company_id uuid := crm.activity_check(p_kind, p_starts_at, p_ends_at, p_company_id, p_lead_id);
begin
    if v_assignee_id <> v_activity.assignee_id then
        perform crm.check_sales_person(v_assignee_id, 'assignee_id');
    end if;
    if (v_activity.kind, v_activity.title, v_activity.assignee_id, v_activity.company_id, v_activity.lead_id,
        v_activity.starts_at, v_activity.ends_at)
        is not distinct from (p_kind, v_title, v_assignee_id, v_company_id, p_lead_id, p_starts_at, p_ends_at) then
        return;
    end if;

    update crm.activities
    set kind = p_kind, title = v_title, assignee_id = v_assignee_id, company_id = v_company_id, lead_id = p_lead_id,
        starts_at = p_starts_at, ends_at = p_ends_at
    where id = p_id;

    -- Null when the change took it out of sight.
    p_row_version := (select a.xmin::text::bigint from crm.activities as a where a.id = p_id);
end
$$;
comment on procedure crm_app.activity_update is 'Changes an activity that is not done yet. Send all the fields, because a company,
    a lead or an end that is left out becomes empty. Only without assigneeId it stays with the same person. When there is a lead,
    the company is the one of the lead. Only a manager can give it to somebody else. An empty rowVersion in the answer means that
    the person who changed it does not see the activity any more.';

reset role;
