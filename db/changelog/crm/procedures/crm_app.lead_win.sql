--liquibase formatted sql

--changeset studio:procedure-crm-app-lead-win runOnChange:true splitStatements:false stripComments:false
--comment: The lead, the client and what delivery has to know: all three or none.
set local role crm_owner;

create or replace procedure crm_app.lead_win(p_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_lead crm.leads;
begin
    perform auth_internal.require_permission('leads.manage');
    v_lead := crm.open_lead_lock(p_id, p_row_version);
    p_row_version := crm.lead_move(v_lead, 'won');

    -- Only the first sale makes a client. The update locks the company, so of two sales at the same moment one is the first.
    with became as (
        update crm.companies
        set client_since = now(), client_version = 1
        where id = v_lead.company_id and client_since is null
        returning id, client_version, name
    )
    insert into crm.client_changes (client_id, version, name, is_active)
    select id, client_version, name, true from became;
end
$$;

reset role;
