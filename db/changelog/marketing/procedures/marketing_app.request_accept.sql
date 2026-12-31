--liquibase formatted sql

--changeset studio:procedure-marketing-app-request-accept runOnChange:true splitStatements:false stripComments:false
--comment: The work is good, and the request is done.
set local role app_owner;

create or replace procedure marketing_app.request_accept(p_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('marketing.order');
    v_request marketing.requests := marketing.request_lock(p_id, p_row_version);
begin
    perform marketing.check_status(v_request.status, 'in_review');
    perform marketing.check_orderer(v_request.ordered_by);

    p_row_version := marketing.request_move(v_request, 'done', v_actor_id);
end
$$;
comment on procedure marketing_app.request_accept is 'Accepts work in review and closes the request as done. Only the person who
    ordered it, or a manager, may do it. A request that is done cannot be opened again.';

reset role;
