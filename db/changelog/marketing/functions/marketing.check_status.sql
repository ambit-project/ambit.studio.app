--liquibase formatted sql

--changeset studio:function-marketing-check-status runOnChange:true splitStatements:false stripComments:false
--comment: Refuses a step that the state of the request does not allow.
set local role app_owner;

create or replace function marketing.check_status(p_status text, variadic p_allowed text[]) returns void
    language plpgsql
    immutable
    set search_path = pg_catalog, pg_temp
as $$
begin
    if p_status <> all (p_allowed) then
        raise exception 'This cannot be done now, because the request is %.', replace(p_status, '_', ' ') using errcode = 'U1971';
    end if;
end
$$;

reset role;
