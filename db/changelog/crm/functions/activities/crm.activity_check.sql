--liquibase formatted sql

--changeset studio:function-crm-activity-check runOnChange:true splitStatements:false stripComments:false
--comment: What is wrong with an activity. Returns its company, which is the one of the lead when there is a lead.
set local role app_owner;

create or replace function crm.activity_check(
    p_kind text, p_starts_at timestamptz, p_ends_at timestamptz, p_company_id uuid, p_lead_id uuid) returns uuid
    language plpgsql
    stable
    set search_path = pg_catalog, pg_temp
as $$
begin
    if p_kind is null or p_kind not in ('task', 'call', 'meeting', 'follow_up') then
        raise exception 'Choose a task, a call, a meeting or a follow-up.' using errcode = 'U1033', column = 'kind';
    end if;
    if p_starts_at is null then
        raise exception 'Enter when it starts.' using errcode = 'U1001', column = 'starts_at';
    end if;
    if p_ends_at < p_starts_at then
        raise exception 'The end cannot be before the start.' using errcode = 'U1031', column = 'ends_at';
    end if;
    return crm.company_of(p_company_id, p_lead_id);
end
$$;

reset role;
