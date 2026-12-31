--liquibase formatted sql

--changeset studio:procedure-delivery-app-project-update runOnChange:true splitStatements:false stripComments:false
--comment: The name, the leader and the days of an open project. The client and the code never change.
set local role app_owner;

create or replace procedure delivery_app.project_update(
    p_id uuid, p_name text, p_manager_id uuid, inout p_row_version bigint, p_starts_on date default null,
    p_ends_on date default null)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('projects.manage');
    v_name text := delivery.clean_text(p_name, 'name', 200, 'Enter the name of the project.');
    v_project delivery.projects := delivery.project_lock(p_id, p_row_version);
begin
    if v_project.status in ('done', 'cancelled') then
        raise exception 'This project is closed.' using errcode = 'U1923';
    end if;
    perform delivery.check_project(p_manager_id, p_starts_on, p_ends_on);
    if (v_project.name, v_project.manager_id, v_project.starts_on, v_project.ends_on)
        is not distinct from (v_name, p_manager_id, p_starts_on, p_ends_on) then
        return;
    end if;

    update delivery.projects
    set name = v_name, manager_id = p_manager_id, starts_on = p_starts_on, ends_on = p_ends_on
    where id = p_id;

    select t.xmin::text::bigint into p_row_version from delivery.projects as t where t.id = p_id;
end
$$;
comment on procedure delivery_app.project_update is 'Changes the name, the leader and the days of an open project. Send all the
    fields, because a day that is left out becomes empty. The client and the code never change.';

reset role;
