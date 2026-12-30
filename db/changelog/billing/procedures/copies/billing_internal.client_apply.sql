--liquibase formatted sql

--changeset studio:procedure-billing-internal-client-apply runOnChange:true splitStatements:false stripComments:false
--comment: Writes a change of a client that came from the CRM. The same change again, or an older one, does nothing.
set local role billing_owner;

create or replace procedure billing_internal.client_apply(
    p_client_id uuid, p_version integer, p_name text, p_is_active boolean, p_tax_id text, p_address text, p_country_code text,
    p_email text)
    language sql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    insert into billing.clients as c (id, name, tax_id, address, country_code, email, is_active, version)
    values (p_client_id, p_name, p_tax_id, p_address, p_country_code, p_email, p_is_active, p_version)
    on conflict (id) do update
    set name = excluded.name, tax_id = excluded.tax_id, address = excluded.address, country_code = excluded.country_code,
        email = excluded.email, is_active = excluded.is_active, version = excluded.version
    where c.version < excluded.version
$$;

grant execute on procedure billing_internal.client_apply to studio_billing;

reset role;
