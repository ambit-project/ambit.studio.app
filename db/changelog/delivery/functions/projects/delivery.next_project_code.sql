--liquibase formatted sql

--changeset studio:function-delivery-next-project-code runOnChange:true splitStatements:false stripComments:false
--comment: The next number of the year. Other new projects wait for the end of the transaction, so no number is missing.
set local role delivery_owner;

create or replace function delivery.next_project_code(p_at timestamptz) returns text
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_year integer := extract(year from p_at at time zone 'Europe/Warsaw');
    v_number integer;
begin
    -- The first project of a year adds the row, the next ones change it. A sequence would lose a number when a transaction fails.
    insert into delivery.project_numbers as n (year, last_number)
    values (v_year, 1)
    on conflict (year) do update set last_number = n.last_number + 1
    returning last_number into v_number;
    return format('P-%s-%s', v_year, lpad(v_number::text, greatest(3, length(v_number::text)), '0'));
end
$$;

reset role;
