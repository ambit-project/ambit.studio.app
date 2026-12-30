--liquibase formatted sql

--changeset studio:function-auth-internal-profile-sign-ins runOnChange:true splitStatements:false stripComments:false
--comment: The last attempts to sign in as this person, also the failed ones. They are kept for 30 days.
set local role auth_owner;

create or replace function auth_internal.profile_sign_ins(p_user_id uuid)
    returns table (id bigint, address text, browser text, succeeded boolean, attempted_at timestamptz)
    language plpgsql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
begin
    perform auth_internal.profile_access(p_user_id);
    return query
        select a.id, host(a.address), a.browser::text, a.succeeded, a.attempted_at
        from auth.sign_in_attempts as a
        where a.user_id = p_user_id
        order by a.id desc
        limit 10;
end
$$;

grant execute on function auth_internal.profile_sign_ins to studio_gateway;

reset role;
