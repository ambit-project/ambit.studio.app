--liquibase formatted sql

--changeset studio:procedure-crm-app-offer-change runOnChange:true splitStatements:false stripComments:false
--comment: Until when a draft is valid.
set local role app_owner;

create or replace procedure crm_app.offer_change(
    p_id uuid, p_valid_until date, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('leads.manage');
    v_offer crm.offers := crm.open_offer_lock(p_id, p_row_version, 'draft');
begin
    perform crm.check_valid_until(p_valid_until);
    if v_offer.valid_until = p_valid_until then
        return;
    end if;
    update crm.offers set valid_until = p_valid_until where id = p_id;
    select o.xmin::text::bigint into p_row_version from crm.offers as o where o.id = p_id;
end
$$;
comment on procedure crm_app.offer_change is 'Changes until when an offer is valid, from today to a year from now. Only in a draft
    of an open lead.';

reset role;
