--liquibase formatted sql

--changeset studio:function-crm-check-taker runOnChange:true splitStatements:false stripComments:false
--comment: What is taken belongs to one person. A sales manager can help when that person is away.
set local role app_owner;

create or replace function crm.check_taker(p_prospect crm.prospects) returns void
    language plpgsql
    stable
    set search_path = pg_catalog, pg_temp
as $$
begin
    -- A free one has nobody, so the comparison is null and nobody is refused.
    if p_prospect.taker_id <> auth_internal.actor_id() and not auth_internal.has_permission('leads.all') then
        raise exception 'Only the person who has taken this prospect, or a sales manager, can do it.' using errcode = 'U1304';
    end if;
end
$$;

reset role;
