--liquibase formatted sql

--changeset studio:function-crm-clean-website runOnChange:true splitStatements:false stripComments:false
--comment: An address of a page that is safe to click: only http and https, so it can never run a script. The server never opens it.
set local role app_owner;

create or replace function crm.clean_website(p_value text) returns text
    language plpgsql
    immutable
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_value text := crm.clean_text(p_value, 'website', 490);
    -- Up to the end of the host. Its letters mean the same in both sizes, and the rest of the address does not.
    v_site text;
begin
    -- People write example.com. With a colon before the first slash it could be another scheme, so it is left as it is.
    if v_value ~ '^[^/:]+\.[^/:]+(/.*)?$' then
        v_value := 'https://' || v_value;
    end if;
    -- In https://bank.example@other.example the page is the second one.
    if v_value ~* '^https?://[^/?#]*@' then
        raise exception 'An address cannot have a login or a password in it.' using errcode = 'U1094', column = 'website';
    end if;
    -- The host has no signs that a browser reads in another way, such as a backslash or a percent.
    if v_value !~* '^https?://[^[:space:][:cntrl:]/?#@:%\\"<>\[\]]+(:[0-9]{1,5})?([/?#][^[:space:][:cntrl:]\\"<>]*)?$' then
        raise exception 'Enter an address of a website, e.g. https://example.com.' using errcode = 'U1094', column = 'website';
    end if;
    v_site := substring(v_value from '^[^/]+//[^/?#]+');
    return lower(v_site) || substr(v_value, length(v_site) + 1);
end
$$;

reset role;
