--liquibase formatted sql

--changeset studio:function-auth-internal-profile-access runOnChange:true splitStatements:false stripComments:false
--comment: Everybody sees their own profile, and whoever manages accounts sees all of them.
set local role auth_owner;

create or replace function auth_internal.profile_access(p_user_id uuid) returns void
    language plpgsql
    stable
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.actor_id();
begin
    if v_actor_id is null then
        raise exception 'No actor in this transaction.' using errcode = 'U0001';
    end if;
    -- A temporary password gives no permission, and the own profile is no exception.
    if not auth_internal.has_permission('accounts.manage') and not exists (
        select from auth.users as u where u.id = v_actor_id and u.id = p_user_id and not u.must_change_password
    ) then
        raise exception 'You are not allowed to do this.' using errcode = 'U1300';
    end if;
    if not exists (select from auth.users as u where u.id = p_user_id) then
        raise exception 'This account does not exist.' using errcode = 'U1401';
    end if;
end
$$;

reset role;
