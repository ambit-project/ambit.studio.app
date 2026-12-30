--liquibase formatted sql

--changeset studio:function-crm-lead-lock runOnChange:true splitStatements:false stripComments:false
--comment: The lead as somebody has seen it. A lead of another person does not exist for those who may not see it.
set local role crm_owner;

create or replace function crm.lead_lock(p_id uuid, p_row_version bigint) returns crm.leads
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_lead crm.leads;
    v_row_version bigint;
begin
    -- xmin is the transaction that wrote this version of the row, so it changes with every update by itself. It has no direct cast
    -- to a number. The lock holds until the end of the transaction, so nobody can change the row after this check.
    select l.xmin::text::bigint into v_row_version from crm.leads as l where l.id = p_id for update;
    if not found then
        raise exception 'This lead does not exist.' using errcode = 'U1402';
    end if;
    if v_row_version is distinct from p_row_version then
        raise exception 'Someone changed this lead in the meantime. Reload it and try again.' using errcode = 'U1901';
    end if;
    select l.* into v_lead from crm.leads as l where l.id = p_id;
    return v_lead;
end
$$;

reset role;
