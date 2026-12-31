--liquibase formatted sql

--changeset studio:procedure-delivery-app-project-create runOnChange:true splitStatements:false stripComments:false
--comment: A new project for an active client. It is led by the person who adds it, unless they choose somebody else.
set local role app_owner;

create or replace procedure delivery_app.project_create(
    p_client_id uuid, p_name text, out p_id uuid, p_manager_id uuid default null, p_starts_on date default null,
    p_ends_on date default null)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('projects.manage');
    v_name text := delivery.clean_text(p_name, 'name', 200, 'Enter the name of the project.');
    v_manager_id uuid := coalesce(p_manager_id, v_actor_id);
begin
    perform delivery.check_project(v_manager_id, p_starts_on, p_ends_on);
    -- The lock keeps the client active until the project is saved.
    perform 1 from delivery.clients as c where c.id = p_client_id and c.is_active for share;
    if not found then
        raise exception 'Choose an active client.' using errcode = 'U1041', column = 'client_id';
    end if;

    insert into delivery.projects (code, name, client_id, manager_id, starts_on, ends_on)
    values (delivery.next_project_code(now()), v_name, p_client_id, v_manager_id, p_starts_on, p_ends_on)
    returning id into p_id;
    insert into delivery.project_status_history (project_id, to_status, actor_id) values (p_id, 'planned', v_actor_id);
end
$$;
comment on procedure delivery_app.project_create is 'Adds a planned project for an active client and gives it a code. Without
    managerId it is led by the person who sends it. startsOn and endsOn are optional.';

reset role;
