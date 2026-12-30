--liquibase formatted sql

--changeset studio:function-delivery-open-project-check runOnChange:true splitStatements:false stripComments:false
--comment: Nothing new can be done in a closed project. The lock makes closing it wait, so it cannot close with work in it.
set local role delivery_owner;

create or replace function delivery.open_project_check(p_project_id uuid) returns void
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_status text;
begin
    select t.status into v_status from delivery.projects as t where t.id = p_project_id for update;
    if not found then
        raise exception 'This project does not exist.' using errcode = 'U1411';
    end if;
    if v_status in ('done', 'cancelled') then
        raise exception 'This project is closed.' using errcode = 'U1923';
    end if;
end
$$;

reset role;
