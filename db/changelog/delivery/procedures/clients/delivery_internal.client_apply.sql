--liquibase formatted sql

--changeset studio:procedure-delivery-internal-client-apply runOnChange:true splitStatements:false stripComments:false
--comment: Writes a change of a client that came from the CRM. The same change again, or an older one, does nothing.
set local role delivery_owner;

create or replace procedure delivery_internal.client_apply(p_client_id uuid, p_version integer, p_name text, p_is_active boolean)
    language sql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
    insert into delivery.clients as c (id, name, is_active, version)
    values (p_client_id, p_name, p_is_active, p_version)
    on conflict (id) do update set name = excluded.name, is_active = excluded.is_active, version = excluded.version
    -- This is what makes repeating safe. Without a newer version the conflict changes nothing.
    where c.version < excluded.version
$$;

grant execute on procedure delivery_internal.client_apply to studio_delivery;

reset role;
