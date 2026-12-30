--liquibase formatted sql

--changeset studio:function-billing-draft-lock runOnChange:true splitStatements:false stripComments:false
--comment: A draft as somebody has seen it. Others wait until the end of the transaction.
set local role billing_owner;

create or replace function billing.draft_lock(p_id uuid, p_row_version bigint) returns billing.invoices
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_row billing.invoices;
    v_row_version bigint;
begin
    select t.xmin::text::bigint into v_row_version from billing.invoices as t where t.id = p_id for update;
    if not found then
        raise exception 'This invoice does not exist.' using errcode = 'U1421';
    end if;
    -- A new statement, so it sees what somebody has saved while this one was waiting.
    select t.* into v_row from billing.invoices as t where t.id = p_id;
    if v_row.number is not null then
        raise exception 'This invoice is issued, so it never changes. Correct it instead.' using errcode = 'U1931';
    end if;
    if v_row_version is distinct from p_row_version then
        raise exception 'Someone changed this invoice in the meantime. Reload it and try again.' using errcode = 'U1901';
    end if;
    return v_row;
end
$$;

reset role;
