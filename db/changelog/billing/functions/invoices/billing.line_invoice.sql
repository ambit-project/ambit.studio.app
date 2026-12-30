--liquibase formatted sql

--changeset studio:function-billing-line-invoice runOnChange:true splitStatements:false stripComments:false
--comment: To which invoice a line belongs.
set local role billing_owner;

create or replace function billing.line_invoice(p_line_id uuid) returns uuid
    language plpgsql
    stable
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_invoice_id uuid;
begin
    select l.invoice_id into v_invoice_id from billing.invoice_lines as l where l.id = p_line_id;
    if not found then
        raise exception 'This line does not exist.' using errcode = 'U1422';
    end if;
    return v_invoice_id;
end
$$;

reset role;
