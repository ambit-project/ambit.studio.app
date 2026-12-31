--liquibase formatted sql

--changeset studio:procedure-billing-app-seller-change runOnChange:true splitStatements:false stripComments:false
--comment: Our own company, as on every invoice issued from now on. The first time there is no version yet.
set local role app_owner;

create or replace procedure billing_app.seller_change(
    p_name text, p_tax_id text, p_address text, p_bank_account text, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('billing.manage');
    v_name text := billing.clean_text(p_name, 'name', 200, 'Enter the name of your company.');
    v_tax_id text := regexp_replace(p_tax_id, '^PL|[\s-]', '', 'g');
    v_address text := billing.clean_text(p_address, 'address', 300, 'Enter the address.');
    v_bank_account text := upper(regexp_replace(p_bank_account, '\s', '', 'g'));
    v_row_version bigint;
begin
    if v_tax_id is null or v_tax_id !~ '^[0-9]{10}$' then
        raise exception 'Enter a tax number (NIP) with 10 digits.' using errcode = 'U1061', column = 'tax_id';
    end if;
    if v_bank_account is null or v_bank_account !~ '^([A-Z]{2})?[0-9]{2}[0-9A-Z]{11,30}$' then
        raise exception 'Enter the number of a bank account.' using errcode = 'U1078', column = 'bank_account';
    end if;
    select t.xmin::text::bigint into v_row_version from billing.sellers as t for update;
    if v_row_version is distinct from p_row_version then
        raise exception 'Someone changed this in the meantime. Reload it and try again.' using errcode = 'U1901';
    end if;

    if v_row_version is null then
        insert into billing.sellers (name, tax_id, address, bank_account) values (v_name, v_tax_id, v_address, v_bank_account);
    else
        update billing.sellers set name = v_name, tax_id = v_tax_id, address = v_address, bank_account = v_bank_account;
    end if;
    select t.xmin::text::bigint into p_row_version from billing.sellers as t;
end
$$;
comment on procedure billing_app.seller_change is 'Changes the data of our own company on invoices issued from now on. The issued
    ones stay as they were. taxId is a NIP with 10 digits. The first time, when there is no data yet, rowVersion is empty.';

reset role;
