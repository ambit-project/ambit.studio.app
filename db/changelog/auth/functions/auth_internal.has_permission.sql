--liquibase formatted sql

--changeset studio:function-auth-internal-has-permission runOnChange:true splitStatements:false stripComments:false
--comment: Whether the actor has the permission. Row-level security asks it with the rights of whoever reads.
set local role auth_owner;

create or replace function auth_internal.has_permission(p_permission text) returns boolean
    language sql
    stable
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    select exists (
        select 1
        from auth.users as u
        join auth.user_roles as ur on ur.user_id = u.id
        join auth.role_permissions as rp on rp.role = ur.role
        where u.id = auth_internal.actor_id()
          and u.is_active
          and not u.must_change_password
          and rp.permission = p_permission
    )
$$;

grant execute on function auth_internal.has_permission to crm_owner, delivery_owner, billing_owner,
    studio_crm, studio_delivery, studio_billing;

reset role;
