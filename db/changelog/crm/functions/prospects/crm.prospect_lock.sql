--liquibase formatted sql

--changeset studio:function-crm-prospect-lock runOnChange:true splitStatements:false stripComments:false
--comment: The prospect as somebody has seen it, in one of the allowed states. Others wait until the end of the transaction.
set local role app_owner;

create or replace function crm.prospect_lock(p_id uuid, p_row_version bigint, variadic p_allowed text[]) returns crm.prospects
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_row crm.prospects;
    v_row_version bigint;
begin
    -- xmin is the transaction that wrote this version of the row, so it changes with every update by itself. It has no direct cast
    -- to a number. The lock holds until the end of the transaction, so nobody can change the row after this check.
    select t.xmin::text::bigint into v_row_version from crm.prospects as t where t.id = p_id for update;
    if not found then
        raise exception 'This prospect does not exist.' using errcode = 'U1409';
    end if;
    select t.* into v_row from crm.prospects as t where t.id = p_id;
    -- Before the version, so whoever was slower learns what has happened, and not only that something has.
    if v_row.status <> all (p_allowed) then
        raise exception '%', case v_row.status
            when 'new' then 'Nobody has taken this prospect yet.'
            when 'taken' then format('%s has already taken this prospect.',
                                     coalesce((select p.name from auth_internal.people as p where p.id = v_row.taker_id), 'Somebody'))
            when 'converted' then 'This prospect already has its company.'
            else 'This prospect was rejected. Restore it first.'
        end using errcode = 'U1981';
    end if;
    if v_row_version is distinct from p_row_version then
        raise exception 'Someone changed this prospect in the meantime. Reload it and try again.' using errcode = 'U1901';
    end if;
    return v_row;
end
$$;

reset role;
