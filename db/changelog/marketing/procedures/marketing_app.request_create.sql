--liquibase formatted sql

--changeset studio:procedure-marketing-app-request-create runOnChange:true splitStatements:false stripComments:false
--comment: A new request, not taken by anybody yet.
set local role app_owner;

create or replace procedure marketing_app.request_create(
    p_kind text, p_title text, p_due_on date, out p_id uuid, p_channel text default null, p_description text default null)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('marketing.order');
    v_title text := marketing.clean_text(p_title, 'title', 200, 'Enter a title.');
    v_description text := marketing.clean_text(p_description, 'description', 4000);
begin
    perform marketing.check_request(p_kind, p_channel, p_due_on);

    insert into marketing.requests (kind, channel, title, description, due_on, ordered_by)
    values (p_kind, p_channel, v_title, v_description, p_due_on, v_actor_id)
    returning id into p_id;
    insert into marketing.request_status_history (request_id, to_status, actor_id) values (p_id, 'new', v_actor_id);
end
$$;
comment on procedure marketing_app.request_create is 'Orders a campaign or a post from marketing, in the name of the person who
    sends it. It waits as new until somebody from marketing takes it. A post needs a channel (linkedin, facebook, instagram or
    other), and a campaign has none. dueOn is the day when it has to be ready, today or later.';

reset role;
