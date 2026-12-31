--liquibase formatted sql

--changeset studio:function-marketing-request-move runOnChange:true splitStatements:false stripComments:false
--comment: One step of a request together with its history. The procedures have checked that it is allowed. Returns the new version.
set local role app_owner;

create or replace function marketing.request_move(
    p_request marketing.requests, p_status text, p_actor_id uuid, p_assignee_id uuid default null, p_result text default null,
    p_comment text default null) returns bigint
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_row_version bigint;
begin
    update marketing.requests
    set status = p_status,
        assignee_id = coalesce(p_assignee_id, assignee_id),
        result = coalesce(p_result, result),
        closed_at = case when p_status in ('done', 'cancelled') then now() end
    where id = p_request.id;
    insert into marketing.request_status_history (request_id, from_status, to_status, actor_id, comment)
    values (p_request.id, p_request.status, p_status, p_actor_id, p_comment);

    select r.xmin::text::bigint into v_row_version from marketing.requests as r where r.id = p_request.id;
    return v_row_version;
end
$$;

reset role;
