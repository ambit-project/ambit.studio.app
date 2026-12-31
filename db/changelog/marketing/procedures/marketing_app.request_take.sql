--liquibase formatted sql

--changeset studio:procedure-marketing-app-request-take runOnChange:true splitStatements:false stripComments:false
--comment: Somebody from marketing starts the work, or takes it over from another person who is away.
set local role app_owner;

create or replace procedure marketing_app.request_take(p_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('marketing.work');
    v_request marketing.requests := marketing.request_lock(p_id, p_row_version);
begin
    perform marketing.check_status(v_request.status, 'new', 'in_progress');
    if v_request.assignee_id = v_actor_id then
        return;
    end if;

    p_row_version := marketing.request_move(v_request, 'in_progress', v_actor_id, p_assignee_id => v_actor_id);
end
$$;
comment on procedure marketing_app.request_take is 'The person who sends it starts to work on a new request, or takes over one in
    progress from somebody else. Taking a request that is already theirs changes nothing.';

reset role;
