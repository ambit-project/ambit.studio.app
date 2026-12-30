--liquibase formatted sql

--changeset studio:function-delivery-service-charge runOnChange:true splitStatements:false stripComments:false
--comment: Notes what the client has to pay for this service: for a period, or for the whole work when there is none.
--comment: The caller holds the lock of the service. What is free is not charged.
set local role delivery_owner;

create or replace function delivery.service_charge(p_service delivery.project_services, p_period daterange) returns void
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_charged_until date;
begin
    if p_service.net_price = 0 then
        return;
    end if;
    -- Possible after somebody has moved the day back by hand.
    select max(upper(c.period)) into v_charged_until
    from delivery.charges as c
    where c.service_id = p_service.id and c.period && p_period;
    if v_charged_until is not null then
        raise exception 'This service is already charged until %. Change the day until which it is paid for.',
            to_char(v_charged_until, 'FMDD Mon YYYY') using errcode = 'U1925';
    end if;

    insert into delivery.charges (service_id, name, domain_name, net_price, currency_code, period)
    values (p_service.id, p_service.name, p_service.domain_name, p_service.net_price, p_service.currency_code, p_period);
end
$$;

reset role;
