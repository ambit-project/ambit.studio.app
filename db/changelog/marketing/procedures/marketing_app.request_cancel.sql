--liquibase formatted sql

--changeset studio:procedure-marketing-app-request-cancel runOnChange:true splitStatements:false stripComments:false
--comment: No longer needed. Whoever has taken it stays on it, so it is known who worked.
set local role app_owner;

create or replace procedure marketing_app.request_cancel(p_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('marketing.order');
    v_request marketing.requests := marketing.request_lock(p_id, p_row_version);
begin
    perform marketing.check_status(v_request.status, 'new', 'in_progress', 'in_review');
    perform marketing.check_orderer(v_request.ordered_by);

    p_row_version := marketing.request_move(v_request, 'cancelled', v_actor_id);
end
$$;

reset role;
