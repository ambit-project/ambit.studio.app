--liquibase formatted sql

--changeset studio:procedure-auth-internal-own-avatar-set runOnChange:true splitStatements:false stripComments:false
--comment: The actor changes their own picture. Of two changes at once the later one stays. Returns the file that nobody needs any more.
set local role auth_owner;

create or replace procedure auth_internal.own_avatar_set(p_file_key uuid, out p_old_key uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.actor_id();
begin
    perform auth_internal.profile_access(v_actor_id);
    -- Locks the person, because there may be no picture to lock yet.
    perform from auth.users as u where u.id = v_actor_id for no key update;
    select a.file_key into p_old_key from auth.avatars as a where a.user_id = v_actor_id;
    insert into auth.avatars (user_id, file_key) values (v_actor_id, p_file_key)
    on conflict (user_id) do update set file_key = excluded.file_key, changed_at = now();
end
$$;

grant execute on procedure auth_internal.own_avatar_set to studio_gateway;

reset role;
