--liquibase formatted sql

--changeset studio:function-delivery-check-project runOnChange:true splitStatements:false stripComments:false
--comment: Who can lead a project, and in what order its days are.
set local role delivery_owner;

create or replace function delivery.check_project(p_manager_id uuid, p_starts_on date, p_ends_on date) returns void
    language plpgsql
    stable
    set search_path = pg_catalog, pg_temp
as $$
begin
    if not exists (
        select 1
        from auth_internal.people as p
        join auth_internal.people_permissions as pp on pp.user_id = p.id
        where p.id = p_manager_id and p.is_active and pp.permission = 'projects.manage'
    ) then
        raise exception 'This person does not work on projects.' using errcode = 'U1042', column = 'manager_id';
    end if;
    if p_ends_on < p_starts_on then
        raise exception 'The end cannot be before the start.' using errcode = 'U1031', column = 'ends_on';
    end if;
end
$$;

reset role;
