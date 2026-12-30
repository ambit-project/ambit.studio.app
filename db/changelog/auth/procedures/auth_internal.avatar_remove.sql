--liquibase formatted sql

--changeset studio:procedure-auth-internal-avatar-remove runOnChange:true splitStatements:false stripComments:false
--comment: By the person or by whoever manages accounts. Removing it again is a success. Returns the file that nobody needs any more.
set local role auth_owner;

create or replace procedure auth_internal.avatar_remove(p_user_id uuid, out p_old_key uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    perform auth_internal.profile_access(p_user_id);
    delete from auth.avatars where user_id = p_user_id returning file_key into p_old_key;
end
$$;

grant execute on procedure auth_internal.avatar_remove to studio_gateway;

reset role;
