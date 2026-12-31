--liquibase formatted sql

--changeset studio:function-crm-prospect-move runOnChange:true splitStatements:false stripComments:false
--comment: One step of a prospect. The procedures have checked that it is allowed. Returns the new version.
set local role app_owner;

create or replace function crm.prospect_move(
    p_id uuid, p_status text, p_taker_id uuid default null, p_company_id uuid default null, p_rejected_reason text default null)
    returns bigint
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_row_version bigint;
begin
    update crm.prospects
    set status = p_status, taker_id = p_taker_id, company_id = p_company_id, rejected_reason = p_rejected_reason
    where id = p_id;
    select p.xmin::text::bigint into v_row_version from crm.prospects as p where p.id = p_id;
    return v_row_version;
end
$$;

reset role;
