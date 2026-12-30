--liquibase formatted sql

--changeset studio:function-crm-next-offer-number runOnChange:true splitStatements:false stripComments:false
--comment: The next number in this year. Others who make an offer wait here until the end of the transaction, so nobody gets the same one.
set local role app_owner;

create or replace function crm.next_offer_number() returns text
    language sql
    volatile
    set search_path = pg_catalog, pg_temp
as $$
    insert into crm.offer_numbers as n (year, last_number)
    values (extract(year from crm.today())::integer, 1)
    on conflict (year) do update set last_number = n.last_number + 1
    returning format('OF-%s-%s', n.year, lpad(n.last_number::text, greatest(4, length(n.last_number::text)), '0'))
$$;

reset role;
