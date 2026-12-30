--liquibase formatted sql

--changeset studio:function-crm-offer-recalculate runOnChange:true splitStatements:false stripComments:false
--comment: The sum of a draft after a change of its lines. Returns the new version.
set local role app_owner;

create or replace function crm.offer_recalculate(p_id uuid) returns bigint
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_row_version bigint;
begin
    -- Also when the sum is the same: a new version tells others that the lines are different.
    update crm.offers as o
    set net = (select coalesce(sum(l.net), 0) from crm.offer_lines as l where l.offer_id = p_id)
    where o.id = p_id;

    select o.xmin::text::bigint into v_row_version from crm.offers as o where o.id = p_id;
    return v_row_version;
end
$$;

reset role;
