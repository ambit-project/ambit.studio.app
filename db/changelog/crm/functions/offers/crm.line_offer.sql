--liquibase formatted sql

--changeset studio:function-crm-line-offer runOnChange:true splitStatements:false stripComments:false
--comment: To which offer a line belongs.
set local role app_owner;

create or replace function crm.line_offer(p_line_id uuid) returns uuid
    language plpgsql
    stable
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_offer_id uuid;
begin
    select l.offer_id into v_offer_id from crm.offer_lines as l where l.id = p_line_id;
    if not found then
        raise exception 'This line does not exist.' using errcode = 'U1432';
    end if;
    return v_offer_id;
end
$$;

reset role;
