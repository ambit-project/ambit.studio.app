--liquibase formatted sql

--changeset studio:function-crm-logo-change runOnChange:true splitStatements:false stripComments:false
--comment: Puts another logo in place of the present one, or none.
set local role app_owner;

create or replace function crm.logo_change(p_company_id uuid, p_file_key uuid, p_actor_id uuid) returns void
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_old_key uuid;
begin
    -- Against another change, and against an offer that is just being approved with the old logo.
    perform from crm.companies as c where c.id = p_company_id for update;
    if not found then
        raise exception 'This company does not exist.' using errcode = 'U1403';
    end if;
    delete from crm.company_logos as l where l.company_id = p_company_id returning l.file_key into v_old_key;
    if p_file_key is not null then
        insert into crm.company_logos (company_id, file_key, added_by) values (p_company_id, p_file_key, p_actor_id);
    end if;
    perform crm.logo_forget(v_old_key);
end
$$;

reset role;
