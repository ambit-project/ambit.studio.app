--liquibase formatted sql

--changeset studio:procedure-presales-app-prospect-take runOnChange:true splitStatements:false stripComments:false
--comment: A sales person decides to talk to this company. Of two at once the second is refused.
set local role app_owner;

create or replace procedure presales_app.prospect_take(p_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('prospects.take');
    v_prospect crm.prospects := crm.prospect_lock(p_id, p_row_version, 'new');
begin
    p_row_version := crm.prospect_move(p_id, 'taken', p_taker_id => v_actor_id);
end
$$;
comment on procedure presales_app.prospect_take is 'The person who sends it takes a new prospect, to talk to this company. When
    somebody else was faster, it is refused.';

reset role;
