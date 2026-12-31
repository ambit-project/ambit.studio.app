--liquibase formatted sql

--changeset studio:function-marketing-work-lock runOnChange:true splitStatements:false stripComments:false
--comment: The request, for the person who works on it. Without a version, because files and links do not change its fields, and somebody
--comment: may add a few at once. The lock makes them wait for a change of the state, and the state for them.
set local role app_owner;

create or replace function marketing.work_lock(p_request_id uuid, variadic p_allowed text[]) returns marketing.requests
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('marketing.work');
    v_request marketing.requests;
begin
    select r.* into v_request from marketing.requests as r where r.id = p_request_id for update;
    if not found then
        raise exception 'This request does not exist.' using errcode = 'U1451';
    end if;
    perform marketing.check_status(v_request.status, variadic p_allowed);
    if v_request.assignee_id is distinct from v_actor_id then
        raise exception 'Only the person who works on this request can change its files and links.' using errcode = 'U1303';
    end if;
    return v_request;
end
$$;

reset role;
