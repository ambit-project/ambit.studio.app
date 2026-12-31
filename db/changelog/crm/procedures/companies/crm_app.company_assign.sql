--liquibase formatted sql

--changeset studio:procedure-crm-app-company-assign runOnChange:true splitStatements:false stripComments:false
--comment: Who is responsible for a company. Null leaves it with nobody. The leads and activities stay with their people.
set local role app_owner;

create or replace procedure crm_app.company_assign(p_id uuid, p_responsible_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('companies.manage');
    v_company crm.companies := crm.company_lock(p_id, p_row_version);
begin
    -- Asked after the lock. A sales person takes a free company or gives up their own, and does not take one from a colleague.
    if v_company.responsible_id <> v_actor_id and not auth_internal.has_permission('leads.all') then
        raise exception 'Only a sales manager can change who is responsible for this company.' using errcode = 'U1301';
    end if;
    if v_company.responsible_id is not distinct from p_responsible_id then
        return;
    end if;
    if p_responsible_id is not null then
        perform crm.check_sales_person(p_responsible_id, 'responsible_id');
    end if;

    -- Other services do not know this person, so the version of the client stays.
    update crm.companies set responsible_id = p_responsible_id where id = p_id;

    select c.xmin::text::bigint into p_row_version from crm.companies as c where c.id = p_id;
end
$$;
comment on procedure crm_app.company_assign is 'Changes who is responsible for a company. An empty responsibleId leaves it with
    nobody. A sales person can take a company that nobody has or give up their own, and only a manager can do the rest. The leads
    and activities stay with their people.';

reset role;
