--liquibase formatted sql

--changeset studio:procedure-marketing-app-request-link-delete runOnChange:true splitStatements:false stripComments:false
--comment: For good. The history says who deleted it. What was accepted does not change.
set local role app_owner;

create or replace procedure marketing_app.request_link_delete(p_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    -- Somebody without the permission does not learn whether the link exists.
    v_actor_id uuid := auth_internal.require_permission('marketing.work');
    v_request marketing.requests;
    v_link marketing.request_links;
begin
    select l.* into v_link from marketing.request_links as l where l.id = p_id;
    if not found then
        raise exception 'This link does not exist.' using errcode = 'U1452';
    end if;
    v_request := marketing.work_lock(v_link.request_id, 'in_progress', 'done');
    if v_request.status = 'done' and not v_link.added_after_done then
        raise exception 'This link was accepted together with the work, so it stays.' using errcode = 'U1973';
    end if;

    delete from marketing.request_links as l where l.id = p_id;
end
$$;
comment on procedure marketing_app.request_link_delete is 'Deletes a link for good. Only the person who works on the request may
    do it, while it is in progress. When the request is done, only a link added after that can be deleted, because the others were
    accepted with the work.';

reset role;
