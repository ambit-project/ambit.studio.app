--liquibase formatted sql

--changeset studio:function-delivery-clean-text runOnChange:true splitStatements:false stripComments:false
--comment: A text from a form without spaces around it. Null when empty. The CRM has its own, so that neither needs the other.
set local role delivery_owner;

create or replace function delivery.clean_text(
    p_value text, p_column text, p_max integer, p_missing text default null) returns text
    language plpgsql
    immutable
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_value text := nullif(btrim(p_value), '');
begin
    -- The column means nothing to PostgreSQL here. It tells the form which field to mark.
    if v_value is null and p_missing is not null then
        raise exception '%', p_missing using errcode = 'U1001', column = p_column;
    end if;
    if length(v_value) > p_max then
        raise exception 'This can have at most % characters.', p_max using errcode = 'U1002', column = p_column;
    end if;
    return v_value;
end
$$;

reset role;
