--liquibase formatted sql

--changeset studio:procedure-crm-app-activity-create runOnChange:true splitStatements:false stripComments:false
--comment: Something to do. Without a person it is for whoever adds it.
set local role app_owner;

create or replace procedure crm_app.activity_create(
    p_kind text, p_title text, p_starts_at timestamptz, out p_id uuid, p_ends_at timestamptz default null, p_company_id uuid default null,
    p_lead_id uuid default null, p_assignee_id uuid default null)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('leads.manage');
    v_title text := crm.clean_text(p_title, 'title', 200, 'Enter a title.');
    v_assignee_id uuid := coalesce(p_assignee_id, v_actor_id);
    v_company_id uuid := crm.activity_check(p_kind, p_starts_at, p_ends_at, p_company_id, p_lead_id);
begin
    perform crm.check_sales_person(v_assignee_id, 'assignee_id');

    -- Not from RETURNING, for the same reason as in lead_create.
    p_id := uuidv7();
    insert into crm.activities (id, kind, title, assignee_id, company_id, lead_id, starts_at, ends_at)
    values (p_id, p_kind, v_title, v_assignee_id, v_company_id, p_lead_id, p_starts_at, p_ends_at);
end
$$;
comment on procedure crm_app.activity_create is '@tool Plans something to do. kind is task, call, meeting or follow_up. startsAt and
    endsAt need a time zone. Without assigneeId it is for the person on whose behalf you work. Sent twice, it is there twice.';

reset role;
