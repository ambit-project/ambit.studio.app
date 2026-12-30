--liquibase formatted sql

--changeset studio:function-crm-check-valid-until runOnChange:true splitStatements:false stripComments:false
--comment: Until when an offer may be valid. A mistake in the year is the most common one.
set local role app_owner;

create or replace function crm.check_valid_until(p_valid_until date) returns void
    language plpgsql
    stable
    set search_path = pg_catalog, pg_temp
as $$
begin
    if p_valid_until is null or p_valid_until not between crm.today() and (crm.today() + interval '1 year')::date then
        raise exception 'Choose a day from today to a year from now.' using errcode = 'U1083', column = 'valid_until';
    end if;
end
$$;

reset role;
