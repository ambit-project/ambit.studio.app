--liquibase formatted sql

--changeset studio:function-auth-internal-own-avatar runOnChange:true splitStatements:false stripComments:false
--comment: The picture of the actor, for the menu. Null without one.
set local role auth_owner;

create or replace function auth_internal.own_avatar() returns uuid
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    select a.file_key from auth.avatars as a where a.user_id = auth_internal.actor_id()
$$;

grant execute on function auth_internal.own_avatar to studio_gateway;

reset role;
