--liquibase formatted sql

--changeset studio:procedure-delivery-app-project-change-status runOnChange:true splitStatements:false stripComments:false
--comment: Forward from planned to done, with breaks. Each open project can be cancelled, and then its unfinished work is cancelled too.
--comment: What is paid for each month or year stays, because the client may still need the domain.
set local role app_owner;

create or replace procedure delivery_app.project_change_status(p_id uuid, p_status text, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('projects.manage');
    v_project delivery.projects;
begin
    if p_status is null or p_status not in ('planned', 'active', 'on_hold', 'done', 'cancelled') then
        raise exception 'Choose planned, active, on hold, done or cancelled.' using errcode = 'U1044', column = 'status';
    end if;
    v_project := delivery.project_lock(p_id, p_row_version);
    if v_project.status = p_status then
        return;
    end if;
    if (v_project.status, p_status) not in (
        ('planned', 'active'), ('planned', 'cancelled'),
        ('active', 'on_hold'), ('active', 'done'), ('active', 'cancelled'),
        ('on_hold', 'active'), ('on_hold', 'done'), ('on_hold', 'cancelled')
    ) then
        raise exception 'A project cannot go from % to %.', replace(v_project.status, '_', ' '), replace(p_status, '_', ' ')
            using errcode = 'U1921';
    end if;
    if p_status = 'done' and exists (
        select 1 from delivery.project_services as s
        where s.project_id = p_id and s.status = 'active' and s.billing = 'one_time'
    ) then
        raise exception 'Finish or cancel the services that are paid for once.' using errcode = 'U1922';
    end if;
    if p_status = 'cancelled' then
        update delivery.project_services
        set status = 'cancelled'
        where project_id = p_id and status = 'active' and billing = 'one_time';
    end if;

    update delivery.projects set status = p_status where id = p_id;
    insert into delivery.project_status_history (project_id, from_status, to_status, actor_id)
    values (p_id, v_project.status, p_status, v_actor_id);

    select t.xmin::text::bigint into p_row_version from delivery.projects as t where t.id = p_id;
end
$$;
comment on procedure delivery_app.project_change_status is 'Moves a project to another state. planned can go to active or
    cancelled. active can go to on_hold, done or cancelled, and on_hold to active, done or cancelled. done and cancelled are the
    end. Before done, all services that are paid for once have to be finished or cancelled. Cancelling the project cancels them
    too, but services paid for each month or year stay.';

reset role;
