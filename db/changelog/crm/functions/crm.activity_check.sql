--liquibase formatted sql

--changeset studio:function-crm-activity-check runOnChange:true splitStatements:false stripComments:false
--comment: What is wrong with an activity. Returns its company, which is the one of the lead when there is a lead.
set local role crm_owner;

create or replace function crm.activity_check(
    p_kind text, p_starts_at timestamptz, p_ends_at timestamptz, p_company_id uuid, p_lead_id uuid) returns uuid
    language plpgsql
    stable
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_company_id uuid := p_company_id;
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
    if p_lead_id is not null then
        select l.company_id into v_company_id from crm.leads as l where l.id = p_lead_id;
        if not found then
            raise exception 'This lead does not exist.' using errcode = 'U1034', column = 'lead_id';
        end if;
    elsif p_company_id is not null and not exists (select 1 from crm.companies as c where c.id = p_company_id) then
        raise exception 'This company does not exist.' using errcode = 'U1026', column = 'company_id';
    end if;
    return v_company_id;
end
$$;

reset role;
