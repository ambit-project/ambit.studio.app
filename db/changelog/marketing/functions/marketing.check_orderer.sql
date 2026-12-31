--liquibase formatted sql

--changeset studio:function-marketing-check-orderer runOnChange:true splitStatements:false stripComments:false
--comment: Who decides about a request: the person who ordered it, or a manager.
set local role app_owner;

create or replace function marketing.check_orderer(p_ordered_by uuid) returns void
    language plpgsql
    stable
    set search_path = pg_catalog, pg_temp
as $$
begin
    if p_ordered_by <> auth_internal.actor_id() and not auth_internal.has_permission('marketing.accept_all') then
        raise exception 'Only the person who ordered this, or a manager, can do it.' using errcode = 'U1303';
    end if;
end
$$;

reset role;
