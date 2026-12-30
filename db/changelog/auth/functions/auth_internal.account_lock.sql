--liquibase formatted sql

--changeset studio:function-auth-internal-account-lock runOnChange:true splitStatements:false stripComments:false
--comment: Locks an account for a change and checks that nobody changed it since it was read.
set local role auth_owner;

create or replace function auth_internal.account_lock(p_id uuid, p_row_version bigint) returns auth.users
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_user auth.users;
    v_row_version bigint;
begin
    -- xmin is the transaction that wrote this version of the row, so it changes with every update by itself. It has no direct cast
    -- to a number. The lock holds until the end of the transaction, so nobody can change the row after this check.
    select u.xmin::text::bigint into v_row_version from auth.users as u where u.id = p_id for update;
    if not found then
        raise exception 'This account does not exist.' using errcode = 'U1401';
    end if;
    if v_row_version is distinct from p_row_version then
        raise exception 'Someone changed this account in the meantime. Reload it and try again.' using errcode = 'U1901';
    end if;
    select u.* into v_user from auth.users as u where u.id = p_id;
    return v_user;
end
$$;

reset role;
