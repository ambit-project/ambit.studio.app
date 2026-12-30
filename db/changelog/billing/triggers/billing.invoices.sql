--liquibase formatted sql

--changeset studio:trigger-billing-invoices runOnChange:true splitStatements:false stripComments:false
--comment: An issued invoice never changes, and everything else has a history.
set local role billing_owner;

create or replace trigger invoices_issued
    before update or delete on billing.invoices
    for each row execute function billing.refuse_issued();
create or replace trigger invoices_truncate
    before truncate on billing.invoices
    for each statement execute function billing.refuse_issued();

create or replace trigger invoice_lines_issued
    before insert or update or delete on billing.invoice_lines
    for each row execute function billing.refuse_issued();
create or replace trigger invoice_lines_truncate
    before truncate on billing.invoice_lines
    for each statement execute function billing.refuse_issued();

create or replace trigger invoice_vat_issued
    before insert or update or delete on billing.invoice_vat
    for each row execute function billing.refuse_issued();
create or replace trigger invoice_vat_truncate
    before truncate on billing.invoice_vat
    for each statement execute function billing.refuse_issued();

-- The parties are written once, together with the number.
create or replace trigger invoices_log
    after insert or update or delete on billing.invoices
    for each row execute function audit.log_change(
        'id', 'created_at', 'created_by', 'issued_by',
        'buyer_name', 'buyer_tax_id', 'buyer_address', 'buyer_country_code',
        'seller_name', 'seller_tax_id', 'seller_address', 'seller_bank_account');

reset role;
