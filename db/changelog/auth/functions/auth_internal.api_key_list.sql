--liquibase formatted sql

--changeset studio:function-auth-internal-api-key-list runOnChange:true splitStatements:false stripComments:false
--comment: All keys without their hashes, the newest first, for the person who manages them.
set local role app_owner;

create or replace function auth_internal.api_key_list()
    returns table (
        id uuid, name text, beginning text, created_by uuid, created_by_name text, created_at timestamptz,
        valid_until timestamptz, last_used_at timestamptz, state text)
    language plpgsql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    perform auth_internal.require_permission('api_keys.manage');
    return query
        select k.id, k.name::text, k.beginning::text, k.created_by, u.name::text, k.created_at, k.valid_until, k.last_used_at,
               case when k.revoked_at is not null then 'revoked'
                    when k.valid_until <= now() then 'expired'
                    when not auth.api_key_creator_allowed(k.created_by) then 'blocked'
                    else 'active' end
        from auth.api_keys as k
        join auth.users as u on u.id = k.created_by
        order by k.created_at desc, k.id desc;
end
$$;

grant execute on function auth_internal.api_key_list to app;

reset role;
