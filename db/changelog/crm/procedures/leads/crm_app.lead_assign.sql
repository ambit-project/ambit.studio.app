--liquibase formatted sql

--changeset studio:procedure-crm-app-lead-assign runOnChange:true splitStatements:false stripComments:false
--comment: Gives an open lead to somebody else, together with what the previous owner has planned for it.
set local role app_owner;

create or replace procedure crm_app.lead_assign(p_id uuid, p_owner_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_lead crm.leads;
begin
    perform auth_internal.require_permission('leads.manage');
    if not auth_internal.has_permission('leads.all') then
        raise exception 'Only a sales manager can give a lead to somebody else.' using errcode = 'U1301';
    end if;
    v_lead := crm.open_lead_lock(p_id, p_row_version);
    if p_owner_id is null then
        raise exception 'Choose a person.' using errcode = 'U1001', column = 'owner_id';
    end if;
    perform crm.check_sales_person(p_owner_id, 'owner_id');
    if v_lead.owner_id = p_owner_id then
        return;
    end if;

    update crm.leads set owner_id = p_owner_id where id = p_id;
    update crm.activities
    set assignee_id = p_owner_id
    where lead_id = p_id and assignee_id = v_lead.owner_id and done_at is null;

    select l.xmin::text::bigint into p_row_version from crm.leads as l where l.id = p_id;
end
$$;
comment on procedure crm_app.lead_assign is 'Gives an open lead to another sales person. Only a manager may do it. What the
    previous owner has planned for this lead and not done yet goes to the new one too.';

reset role;
