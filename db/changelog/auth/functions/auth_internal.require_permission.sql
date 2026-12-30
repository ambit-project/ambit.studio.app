--liquibase formatted sql

--changeset studio:function-auth-internal-require-permission runOnChange:true splitStatements:false stripComments:false
--comment: The first line of every procedure that changes something. Returns the actor.
set local role auth_owner;

create or replace function auth_internal.require_permission(p_permission text) returns uuid
    language plpgsql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.actor_id();
begin
    if v_actor_id is null then
        raise exception 'No actor in this transaction.' using errcode = 'U0001';
    end if;
    if not auth_internal.has_permission(p_permission) then
        raise exception 'You are not allowed to do this.' using errcode = 'U1300';
    end if;
    return v_actor_id;
end
$$;

grant execute on function auth_internal.require_permission to crm_owner, delivery_owner, billing_owner;

reset role;
