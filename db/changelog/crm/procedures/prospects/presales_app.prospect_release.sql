--liquibase formatted sql

--changeset studio:procedure-presales-app-prospect-release runOnChange:true splitStatements:false stripComments:false
--comment: Gives the prospect back, so somebody else can take it.
set local role app_owner;

create or replace procedure presales_app.prospect_release(p_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('prospects.take');
    v_prospect crm.prospects := crm.prospect_lock(p_id, p_row_version, 'taken');
begin
    perform crm.check_taker(v_prospect);
    p_row_version := crm.prospect_move(p_id, 'new');
end
$$;
comment on procedure presales_app.prospect_release is 'Gives a taken prospect back, so that somebody else can take it. Only the
    person who has taken it, or a manager, may do it.';

reset role;
