--liquibase formatted sql

--changeset studio:function-auth-api-key-creator-allowed runOnChange:true splitStatements:false stripComments:false
--comment: Whether this person may still have keys that work. A key is worth no more than the person who made it.
set local role app_owner;

create or replace function auth.api_key_creator_allowed(p_user_id uuid) returns boolean
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    -- As in has_permission, which knows only the person who asks. With a temporary password nobody has any permission.
    select exists (
        select 1
        from auth.users as u
        join auth.user_roles as ur on ur.user_id = u.id
        join auth.role_permissions as rp on rp.role = ur.role and rp.permission = 'api_keys.manage'
        where u.id = p_user_id and u.is_active and not u.must_change_password)
$$;

reset role;
