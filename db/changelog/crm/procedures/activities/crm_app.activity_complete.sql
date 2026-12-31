--liquibase formatted sql

--changeset studio:procedure-crm-app-activity-complete runOnChange:true splitStatements:false stripComments:false
--comment: Marks it as done, now. A call and a meeting with a company also become an action of the person who had it to do, whoever
--comment: marks it. A follow-up can be done in many ways, so p_action says how: a call, an e-mail or a meeting. Null means nothing.
set local role app_owner;

-- The earlier one, without p_action, would stay next to this one.
drop procedure if exists crm_app.activity_complete(uuid, inout bigint);

create or replace procedure crm_app.activity_complete(
    p_id uuid, inout p_row_version bigint, p_action text default null, p_comment text default null)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('leads.manage');
    v_activity crm.activities := crm.open_activity_lock(p_id, p_row_version);
    v_action text;
begin
    if v_activity.company_id is not null then
        v_action := case
            when v_activity.kind in ('call', 'meeting') then v_activity.kind
            when v_activity.kind = 'follow_up' then p_action
        end;
    end if;
    -- Otherwise somebody would think that it has been counted.
    if p_action is distinct from v_action and p_action is not null then
        raise exception 'This activity cannot be logged as that.' using errcode = 'U1037', column = 'action';
    end if;
    if v_action is null and nullif(btrim(p_comment), '') is not null then
        raise exception 'Choose what you have done to add a comment.' using errcode = 'U1037', column = 'action';
    end if;

    update crm.activities set done_at = now() where id = p_id;
    if v_action is not null then
        perform crm.action_add(
            v_action, v_activity.assignee_id, v_activity.company_id, v_activity.lead_id, p_id, p_comment,
            -- A meeting took place when it was planned. One marked before its time has just ended.
            case when v_activity.kind = 'meeting' then least(v_activity.starts_at, now()) else now() end
        );
    end if;
    select a.xmin::text::bigint into p_row_version from crm.activities as a where a.id = p_id;
end
$$;
comment on procedure crm_app.activity_complete is '@tool Marks an activity as done now. Read it in activities first and send its
    rowVersion. A call and a meeting with a company are also written down as an action. For a follow_up say in action what it was: call,
    email or meeting. comment is only for what becomes an action.';

reset role;
