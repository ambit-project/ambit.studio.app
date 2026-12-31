--liquibase formatted sql

--changeset studio:function-auth-internal-personal-key-use runOnChange:true splitStatements:false stripComments:false
--comment: Finds a key of a person who may work now, and remembers when it was used, at most once a minute. Never says why there is
--comment: none.
set local role app_owner;

create or replace function auth_internal.personal_key_use(p_key_hash bytea) returns table (id uuid, user_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    return query
        select k.id, k.user_id
        from auth.personal_keys as k
        join auth.users as u on u.id = k.user_id
        where k.key_hash = p_key_hash and auth.is_open_key(k) and u.is_active and not u.must_change_password;
    if found then
        update auth.personal_keys as k
        set last_used_at = now()
        where k.key_hash = p_key_hash
          and (k.last_used_at is null or k.last_used_at < now() - interval '1 minute');
    end if;
end
$$;

grant execute on function auth_internal.personal_key_use to app;

reset role;
