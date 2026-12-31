--liquibase formatted sql

--changeset studio:procedure-presales-app-prospect-assign runOnChange:true splitStatements:false stripComments:false
--comment: A sales manager gives the prospect to somebody, also when another person has already taken it.
set local role app_owner;

create or replace procedure presales_app.prospect_assign(p_id uuid, p_taker_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('prospects.take');
    v_prospect crm.prospects := crm.prospect_lock(p_id, p_row_version, 'new', 'taken');
begin
    if not auth_internal.has_permission('leads.all') then
        raise exception 'Only a sales manager can give a prospect to somebody.' using errcode = 'U1301', column = 'taker_id';
    end if;
    perform crm.check_sales_person(p_taker_id, 'taker_id');
    if v_prospect.taker_id = p_taker_id then
        return;
    end if;
    p_row_version := crm.prospect_move(p_id, 'taken', p_taker_id => p_taker_id);
end
$$;
comment on procedure presales_app.prospect_assign is 'Gives a new or taken prospect to a sales person, also when somebody else has
    it. Only a manager may do it.';

reset role;
