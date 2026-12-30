--liquibase formatted sql

--changeset studio:function-auth-internal-require-administrator runOnChange:true splitStatements:false stripComments:false
--comment: Somebody has to be able to manage accounts. Asked after a change, by a procedure that holds the lock of administrators.
set local role auth_owner;

create or replace function auth_internal.require_administrator() returns void
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
begin
    if not exists (
        select 1
        from auth.users as u
        join auth.user_roles as ur on ur.user_id = u.id
        where u.is_active and ur.role = 'admin'
    ) then
        raise exception 'At least one active administrator has to stay.' using errcode = 'U1912';
    end if;
end
$$;

reset role;
