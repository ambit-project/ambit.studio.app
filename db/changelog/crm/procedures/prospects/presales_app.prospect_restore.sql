--liquibase formatted sql

--changeset studio:procedure-presales-app-prospect-restore runOnChange:true splitStatements:false stripComments:false
--comment: A rejected prospect is free again. The reason stays in the history.
set local role app_owner;

create or replace procedure presales_app.prospect_restore(p_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('prospects.take');
    v_prospect crm.prospects := crm.prospect_lock(p_id, p_row_version, 'rejected');
begin
    -- In the meantime the same company could be added again.
    perform crm.check_prospect_tax_id(v_prospect.tax_id, p_id);
    p_row_version := crm.prospect_move(p_id, 'new');
end
$$;
comment on procedure presales_app.prospect_restore is 'Makes a rejected prospect new again, with nobody who has taken it. It is
    refused when the same company has been added to the CRM or to the list in the meantime.';

reset role;
