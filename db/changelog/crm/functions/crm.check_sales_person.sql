--liquibase formatted sql

--changeset studio:function-crm-check-sales-person runOnChange:true splitStatements:false stripComments:false
--comment: To whom a lead or an activity may be given.
set local role app_owner;

create or replace function crm.check_sales_person(p_user_id uuid, p_column text) returns void
    language plpgsql
    stable
    set search_path = pg_catalog, pg_temp
as $$
begin
    -- Giving work to somebody else is for managers.
    if p_user_id <> auth_internal.actor_id() and not auth_internal.has_permission('leads.all') then
        raise exception 'Only a sales manager can give this to somebody else.' using errcode = 'U1301', column = p_column;
    end if;
    if not exists (
        select 1
        from auth_internal.people as p
        join auth_internal.people_permissions as pp on pp.user_id = p.id
        where p.id = p_user_id and p.is_active and pp.permission = 'leads.manage'
    ) then
        raise exception 'This person does not work in sales.' using errcode = 'U1023', column = p_column;
    end if;
end
$$;

reset role;
