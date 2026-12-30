--liquibase formatted sql

--changeset studio:function-delivery-check-service runOnChange:true splitStatements:false stripComments:false
--comment: What a service needs, depending on its kind and on how it is paid for.
set local role delivery_owner;

create or replace function delivery.check_service(
    p_kind text, p_net_price numeric, p_currency_code text, p_billing text, p_domain_name text, p_renews_on date) returns void
    language plpgsql
    immutable
    set search_path = pg_catalog, pg_temp
as $$
begin
    if p_kind is null or p_kind not in ('software', 'it_service', 'cloud', 'domain') then
        raise exception 'Choose software, an IT service, cloud or a domain.' using errcode = 'U1055', column = 'kind';
    end if;
    if p_net_price is null or p_net_price not between 0 and 999999999999 then
        raise exception 'Enter a value from 0 to 999 999 999 999.' using errcode = 'U1024', column = 'net_price';
    end if;
    if p_currency_code is null or p_currency_code not in ('PLN', 'EUR', 'USD') then
        raise exception 'Choose PLN, EUR or USD.' using errcode = 'U1025', column = 'currency_code';
    end if;
    if p_billing is null or p_billing not in ('one_time', 'monthly', 'yearly') then
        raise exception 'Choose once, monthly or yearly.' using errcode = 'U1056', column = 'billing';
    end if;

    if p_kind = 'domain' then
        if p_domain_name is null then
            raise exception 'Enter the domain, e.g. example.com.' using errcode = 'U1051', column = 'domain_name';
        end if;
        -- Letters with accents are fine. An address of a page is not a domain.
        if p_domain_name !~ '^([^\s./:@]{1,63}\.)+[^\s./:@]{2,63}$' then
            raise exception 'This is not a domain. Enter it like example.com.' using errcode = 'U1051', column = 'domain_name';
        end if;
        if p_billing = 'one_time' then
            raise exception 'A domain is paid for each month or year.' using errcode = 'U1053', column = 'billing';
        end if;
    elsif p_domain_name is not null then
        raise exception 'Only a domain has a name of a domain.' using errcode = 'U1054', column = 'domain_name';
    end if;
    if p_billing <> 'one_time' and p_renews_on is null then
        raise exception 'Enter until when it is paid for.' using errcode = 'U1051', column = 'renews_on';
    end if;
    if p_billing = 'one_time' and p_renews_on is not null then
        raise exception 'What is paid for once is not renewed.' using errcode = 'U1052', column = 'renews_on';
    end if;
end
$$;

reset role;
