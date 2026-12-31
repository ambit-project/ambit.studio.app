--liquibase formatted sql

--changeset studio:function-crm-clean-email runOnChange:true splitStatements:false stripComments:false
--comment: Only the shape. Whether the address exists is known after sending a message.
set local role app_owner;

-- The earlier one, without the last parameter, would stay next to this one.
drop function if exists crm.clean_email(text);

create or replace function crm.clean_email(p_value text, p_column text default 'email') returns text
    language plpgsql
    immutable
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_value text := crm.clean_text(p_value, p_column, 254);
begin
    if v_value !~ '^[^@\s]+@[^@\s]+$' then
        raise exception 'This is not an e-mail address.' using errcode = 'U1062', column = p_column;
    end if;
    return v_value;
end
$$;

reset role;
