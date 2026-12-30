--liquibase formatted sql

--changeset studio:function-crm-client-changed runOnChange:true splitStatements:false stripComments:false
--comment: Tells every other service what a client looks like now. A new service is added only here.
set local role crm_owner;

create or replace function crm.client_changed(p_client_id uuid) returns void
    language sql
    set search_path = pg_catalog, pg_temp
as $$
    insert into crm.client_changes (consumer, client_id, version, name, is_active, tax_id, address, country_code, email)
    select consumer.name, c.id, c.client_version, c.name, true, c.tax_id, c.address, c.country_code, c.email
    from crm.companies as c, unnest(array['delivery', 'billing']) as consumer (name)
    where c.id = p_client_id
$$;

reset role;
