--liquibase formatted sql

--changeset studio:procedure-presales-app-prospect-reject runOnChange:true splitStatements:false stripComments:false
--comment: Nobody is going to talk to this company. A free one can be rejected without taking it first.
set local role app_owner;

create or replace procedure presales_app.prospect_reject(p_id uuid, p_reason text, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('prospects.take');
    v_reason text := crm.clean_text(p_reason, 'reason', 500, 'Write why.');
    v_prospect crm.prospects := crm.prospect_lock(p_id, p_row_version, 'new', 'taken');
begin
    perform crm.check_taker(v_prospect);
    p_row_version := crm.prospect_move(p_id, 'rejected', p_taker_id => v_prospect.taker_id, p_rejected_reason => v_reason);
end
$$;
comment on procedure presales_app.prospect_reject is 'Closes a new or taken prospect with the reason, because nobody is going to
    talk to this company. When it is taken, only the person who has it, or a manager, may do it.';

reset role;
