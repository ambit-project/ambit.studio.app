--liquibase formatted sql

--changeset studio:procedure-marketing-app-request-link-add runOnChange:true splitStatements:false stripComments:false
--comment: A link to a post or a page. Also after the work was accepted, because a post is often published only then.
set local role app_owner;

create or replace procedure marketing_app.request_link_add(p_request_id uuid, p_address text, p_label text, out p_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_request marketing.requests := marketing.work_lock(p_request_id, 'in_progress', 'done');
    v_address text := marketing.clean_address(p_address);
    v_label text := marketing.clean_text(p_label, 'label', 200, 'Say what it is.');
begin
    if exists (select from marketing.request_links as l where l.request_id = p_request_id and l.address = v_address) then
        raise exception 'This request already has this address.' using errcode = 'U1902', column = 'address';
    end if;

    insert into marketing.request_links (request_id, address, label, added_after_done, added_by)
    values (p_request_id, v_address, v_label, v_request.status = 'done', auth_internal.actor_id())
    returning id into p_id;
end
$$;
comment on procedure marketing_app.request_link_add is 'Adds a link to what came out of a request. Only the person who works on it
    may do it, while the request is in progress or after it is done, because a post is often published only then. The address
    starts with http:// or https://, and one request cannot have the same address twice.';

reset role;
