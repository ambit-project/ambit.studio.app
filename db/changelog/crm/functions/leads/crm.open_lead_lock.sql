--liquibase formatted sql

--changeset studio:function-crm-open-lead-lock runOnChange:true splitStatements:false stripComments:false
--comment: The same, for changes that a closed lead does not allow.
set local role app_owner;

create or replace function crm.open_lead_lock(p_id uuid, p_row_version bigint) returns crm.leads
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_lead crm.leads := crm.lead_lock(p_id, p_row_version);
begin
    if v_lead.closed_at is not null then
        raise exception 'This lead is closed. Open it again to change it.' using errcode = 'U1911';
    end if;
    return v_lead;
end
$$;

reset role;
