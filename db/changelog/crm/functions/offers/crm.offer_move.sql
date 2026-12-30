--liquibase formatted sql

--changeset studio:function-crm-offer-move runOnChange:true splitStatements:false stripComments:false
--comment: The only place that changes the status of an offer. Returns the new version.
set local role app_owner;

create or replace function crm.offer_move(p_id uuid, p_status text, p_lost_reason text default null) returns bigint
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_row_version bigint;
begin
    update crm.offers as o
    set status = p_status, lost_reason = p_lost_reason,
        -- The first moment stays when the offer is won or lost later.
        sent_at = case when p_status in ('sent', 'won', 'lost') then coalesce(o.sent_at, now()) end
    where o.id = p_id;

    select o.xmin::text::bigint into v_row_version from crm.offers as o where o.id = p_id;
    return v_row_version;
end
$$;

reset role;
