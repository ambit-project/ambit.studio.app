--liquibase formatted sql

--changeset studio:procedure-auth-internal-profile-key-revoke runOnChange:true splitStatements:false stripComments:false
--comment: Ends a key for good. Everybody ends their own, and whoever manages accounts ends those of all people.
set local role app_owner;

create or replace procedure auth_internal.profile_key_revoke(p_user_id uuid, p_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_key auth.personal_keys;
begin
    perform auth_internal.profile_access(p_user_id);
    select * into v_key from auth.personal_keys as k where k.id = p_id and k.user_id = p_user_id for update;
    if not found then
        raise exception 'This key does not exist.' using errcode = 'U1408';
    end if;
    if v_key.revoked_at is not null then
        raise exception 'This key is already revoked.' using errcode = 'U1917';
    end if;

    update auth.personal_keys as k set revoked_at = now() where k.id = p_id;
end
$$;

grant execute on procedure auth_internal.profile_key_revoke to app;

reset role;
