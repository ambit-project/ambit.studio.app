--liquibase formatted sql

--changeset studio:function-crm-check-temperature runOnChange:true splitStatements:false stripComments:false
--comment: Whether it is worth calling now.
set local role app_owner;

create or replace function crm.check_temperature(p_temperature text) returns void
    language plpgsql
    immutable
    set search_path = pg_catalog, pg_temp
as $$
begin
    if p_temperature is null or p_temperature not in ('hot', 'cold') then
        raise exception 'Choose hot or cold.' using errcode = 'U1066', column = 'temperature';
    end if;
end
$$;

reset role;
