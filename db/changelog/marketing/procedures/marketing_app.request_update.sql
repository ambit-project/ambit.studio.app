--liquibase formatted sql

--changeset studio:procedure-marketing-app-request-update runOnChange:true splitStatements:false stripComments:false
--comment: What is ordered, until somebody takes it.
set local role app_owner;

create or replace procedure marketing_app.request_update(
    p_id uuid, p_kind text, p_title text, p_due_on date, inout p_row_version bigint, p_channel text default null,
    p_description text default null)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('marketing.order');
    v_title text := marketing.clean_text(p_title, 'title', 200, 'Enter a title.');
    v_description text := marketing.clean_text(p_description, 'description', 4000);
    v_request marketing.requests := marketing.request_lock(p_id, p_row_version);
begin
    perform marketing.check_status(v_request.status, 'new');
    perform marketing.check_orderer(v_request.ordered_by);
    perform marketing.check_request(p_kind, p_channel, p_due_on, v_request.due_on);
    if (v_request.kind, v_request.channel, v_request.title, v_request.description, v_request.due_on)
        is not distinct from (p_kind, p_channel, v_title, v_description, p_due_on) then
        return;
    end if;

    update marketing.requests
    set kind = p_kind, channel = p_channel, title = v_title, description = v_description, due_on = p_due_on
    where id = p_id;

    select r.xmin::text::bigint into p_row_version from marketing.requests as r where r.id = p_id;
end
$$;
comment on procedure marketing_app.request_update is 'Changes what is ordered, only while the request is new. Send all the fields,
    because an optional one that is left out becomes empty. Only the person who ordered it, or a manager, may do it. A dueOn that
    has passed may stay, but a new one has to be today or later.';

reset role;
