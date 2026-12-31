--liquibase formatted sql

--changeset studio:view-billing-app-sellers runOnChange:true splitStatements:false stripComments:false
--comment: Our own company: one row, or none before somebody enters it.
set local role app_owner;

create or replace view billing_app.sellers as
select s.id, s.name, s.tax_id, s.address, s.bank_account, s.xmin::text::bigint as row_version
from billing.sellers as s;
comment on view billing_app.sellers is 'Our own company, as it will be on new invoices. One row, or none before somebody enters
    it.';

reset role;
