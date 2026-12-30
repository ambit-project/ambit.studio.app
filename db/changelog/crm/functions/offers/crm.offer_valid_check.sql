--liquibase formatted sql

--changeset studio:function-crm-offer-valid-check runOnChange:true splitStatements:false stripComments:false
--comment: An offer that is out of date cannot go to a client.
set local role app_owner;

create or replace function crm.offer_valid_check(p_offer crm.offers) returns void
    language plpgsql
    stable
    set search_path = pg_catalog, pg_temp
as $$
begin
    if p_offer.valid_until < crm.today() then
        raise exception 'This offer is out of date. Choose a later day in its draft.' using errcode = 'U1954';
    end if;
end
$$;

reset role;
