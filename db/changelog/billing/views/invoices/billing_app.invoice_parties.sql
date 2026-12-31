--liquibase formatted sql

--changeset studio:view-billing-app-invoice-parties runOnChange:true splitStatements:false stripComments:false
--comment: Who sells and who buys. On a draft as they are now, and on an issued invoice as they were then.
set local role app_owner;

create or replace view billing_app.invoice_parties as
select i.id,
       case when i.number is null then c.name else i.buyer_name end as buyer_name,
       case when i.number is null then c.tax_id else i.buyer_tax_id end as buyer_tax_id,
       case when i.number is null then c.address else i.buyer_address end as buyer_address,
       case when i.number is null then c.country_code else i.buyer_country_code end as buyer_country_code,
       case when i.number is null then s.name else i.seller_name end as seller_name,
       case when i.number is null then s.tax_id else i.seller_tax_id end as seller_tax_id,
       case when i.number is null then s.address else i.seller_address end as seller_address,
       case when i.number is null then s.bank_account else i.seller_bank_account end as seller_bank_account
from billing.invoices as i
join billing.clients as c on c.id = i.client_id
left join billing.sellers as s on true;
comment on view billing_app.invoice_parties is 'Who sells and who buys, for each invoice. id is the one of the invoice. For a
    draft it is the data as it is now, and for an issued invoice as it was on that day.';

reset role;
