--liquibase formatted sql

--changeset studio:function-marketing-clean-address runOnChange:true splitStatements:false stripComments:false
--comment: An address that is safe to click: only http and https, so it can never run a script. The server itself never opens it.
set local role app_owner;

create or replace function marketing.clean_address(p_value text) returns text
    language plpgsql
    immutable
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_value text := marketing.clean_text(p_value, 'address', 2000, 'Enter an address.');
    -- Up to the end of the host. Its letters mean the same in both sizes, and the rest of the address does not.
    v_site text;
begin
    -- In https://bank.example@other.example the page is the second one.
    if v_value ~* '^https?://[^/?#]*@' then
        raise exception 'An address cannot have a login or a password in it.' using errcode = 'U1094', column = 'address';
    end if;
    -- The host has no signs that a browser reads in another way, such as a backslash or a percent.
    if v_value !~* '^https?://[^[:space:][:cntrl:]/?#@:%\\"<>\[\]]+(:[0-9]{1,5})?([/?#][^[:space:][:cntrl:]\\"<>]*)?$' then
        raise exception 'Enter a whole address that starts with http:// or https://.' using errcode = 'U1094', column = 'address';
    end if;
    v_site := substring(v_value from '^[^/]+//[^/?#]+');
    return lower(v_site) || substr(v_value, length(v_site) + 1);
end
$$;

reset role;
