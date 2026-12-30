--liquibase formatted sql

--changeset studio:function-crm-action-add runOnChange:true splitStatements:false stripComments:false
--comment: Writes down what a person has done. The company becomes the latest of that person.
set local role app_owner;

create or replace function crm.action_add(
    p_kind text, p_user_id uuid, p_company_id uuid, p_lead_id uuid, p_activity_id uuid, p_comment text,
    p_happened_at timestamptz) returns uuid
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    -- Not from RETURNING, for the same reason as in lead_create.
    v_id uuid := uuidv7();
begin
    if p_kind is null or p_kind not in ('call', 'email', 'meeting') then
        raise exception 'Choose a call, an e-mail or a meeting.' using errcode = 'U1035', column = 'kind';
    end if;
    insert into crm.sales_actions (id, kind, user_id, company_id, lead_id, activity_id, comment, happened_at)
    values (v_id, p_kind, p_user_id, p_company_id, p_lead_id, p_activity_id, crm.clean_text(p_comment, 'comment', 1000),
            p_happened_at);
    perform crm.company_remember(p_user_id, p_company_id);
    return v_id;
end
$$;

reset role;
