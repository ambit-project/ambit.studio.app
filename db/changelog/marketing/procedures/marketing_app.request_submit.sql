--liquibase formatted sql

--changeset studio:procedure-marketing-app-request-submit runOnChange:true splitStatements:false stripComments:false
--comment: The work is ready to be looked at by the person who ordered it.
set local role app_owner;

create or replace procedure marketing_app.request_submit(p_id uuid, p_result text, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('marketing.work');
    v_result text := marketing.clean_text(p_result, 'result', 10000, 'Write what is ready.');
    v_request marketing.requests := marketing.request_lock(p_id, p_row_version);
begin
    perform marketing.check_status(v_request.status, 'in_progress');
    if v_request.assignee_id <> v_actor_id then
        raise exception 'Somebody else works on this request. Take it over first.' using errcode = 'U1303';
    end if;

    p_row_version := marketing.request_move(v_request, 'in_review', v_actor_id, p_result => v_result);
end
$$;

reset role;
