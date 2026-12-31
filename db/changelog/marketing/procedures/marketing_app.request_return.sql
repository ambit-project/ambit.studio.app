--liquibase formatted sql

--changeset studio:procedure-marketing-app-request-return runOnChange:true splitStatements:false stripComments:false
--comment: The work needs a change. It goes back to the same person, with a comment.
set local role app_owner;

create or replace procedure marketing_app.request_return(p_id uuid, p_comment text, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('marketing.order');
    v_comment text := marketing.clean_text(p_comment, 'comment', 2000, 'Write what to improve.');
    v_request marketing.requests := marketing.request_lock(p_id, p_row_version);
begin
    perform marketing.check_status(v_request.status, 'in_review');
    perform marketing.check_orderer(v_request.ordered_by);

    p_row_version := marketing.request_move(v_request, 'in_progress', v_actor_id, p_comment => v_comment);
end
$$;
comment on procedure marketing_app.request_return is 'Sends work in review back to the same person, with a comment on what to
    improve. The request is in progress again. Only the person who ordered it, or a manager, may do it.';

reset role;
