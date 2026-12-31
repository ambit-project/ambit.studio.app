--liquibase formatted sql

--changeset studio:procedure-crm-app-action-log runOnChange:true splitStatements:false stripComments:false
--comment: A call, an e-mail or a meeting that has taken place, always of the person who writes it down. Without a time it is now.
set local role app_owner;

create or replace procedure crm_app.action_log(
    p_kind text, out p_id uuid, p_company_id uuid default null, p_lead_id uuid default null, p_comment text default null,
    p_happened_at timestamptz default null)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('leads.manage');
    v_company_id uuid := crm.company_of(p_company_id, p_lead_id);
begin
    if v_company_id is null then
        raise exception 'Choose a company.' using errcode = 'U1001', column = 'company_id';
    end if;
    if p_happened_at > now() or p_happened_at < now() - interval '7 days' then
        raise exception 'Enter a time from the last 7 days.' using errcode = 'U1036', column = 'happened_at';
    end if;
    p_id := crm.action_add(p_kind, v_actor_id, v_company_id, p_lead_id, null, p_comment, coalesce(p_happened_at, now()));
end
$$;
comment on procedure crm_app.action_log is '@tool Writes down a call, an e-mail or a meeting that has already taken place, as done by
    the person on whose behalf you work. kind is call, email or meeting. Give companyId or leadId. happenedAt is from the last 7 days,
    and without it the present moment. Sent twice, it counts twice.';

reset role;
