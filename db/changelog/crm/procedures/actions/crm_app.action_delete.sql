--liquibase formatted sql

--changeset studio:procedure-crm-app-action-delete runOnChange:true splitStatements:false stripComments:false
--comment: Takes back a mistake. Later the numbers of a day stay as they were, unless a manager corrects them.
set local role app_owner;

create or replace procedure crm_app.action_delete(p_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('leads.manage');
    v_action crm.sales_actions;
begin
    select a.* into v_action from crm.sales_actions as a where a.id = p_id for update;
    if not found then
        raise exception 'This action does not exist.' using errcode = 'U1407';
    end if;
    if not auth_internal.has_permission('leads.all') then
        if v_action.user_id <> v_actor_id then
            raise exception 'You can delete only your own actions.' using errcode = 'U1302';
        end if;
        if (v_action.created_at at time zone 'Europe/Warsaw')::date < (now() at time zone 'Europe/Warsaw')::date then
            raise exception 'You can delete an action only on the day you logged it. Ask a sales manager.' using errcode = 'U1915';
        end if;
    end if;
    delete from crm.sales_actions where id = p_id;
end
$$;
comment on procedure crm_app.action_delete is 'Deletes a call, an e-mail or a meeting that was written down by mistake. A sales
    person can delete only their own, on the day when they wrote it down. A manager can delete any of them at any time.';

reset role;
