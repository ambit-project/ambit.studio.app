--liquibase formatted sql

--changeset studio:function-auth-internal-profile-keys runOnChange:true splitStatements:false stripComments:false
--comment: Keys of a person that still work, without their hashes, the newest first.
set local role app_owner;

create or replace function auth_internal.profile_keys(p_user_id uuid)
    returns table (
        id uuid, name text, beginning text, is_read_only boolean, created_at timestamptz, valid_until timestamptz,
        last_used_at timestamptz)
    language plpgsql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    perform auth_internal.profile_access(p_user_id);
    return query
        select k.id, k.name::text, k.beginning::text, k.is_read_only, k.created_at, k.valid_until, k.last_used_at
        from auth.personal_keys as k
        where k.user_id = p_user_id and auth.is_open_key(k)
        order by k.created_at desc, k.id desc;
end
$$;

grant execute on function auth_internal.profile_keys to app;

reset role;
