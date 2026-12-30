--liquibase formatted sql

--changeset studio:trigger-billing-history runOnChange:true splitStatements:false stripComments:false
--comment: Who has changed payments, terms and the data of our company, and who has skipped a charge.
set local role billing_owner;

create or replace trigger payments_log
    after insert or update or delete on billing.payments
    for each row execute function audit.log_change('id', 'created_at', 'created_by');
create or replace trigger client_terms_log
    after insert or update or delete on billing.client_terms
    for each row execute function audit.log_change('client_id');
create or replace trigger skipped_charges_log
    after insert or update or delete on billing.skipped_charges
    for each row execute function audit.log_change('charge_id', 'actor_id', 'created_at');
create or replace trigger sellers_log
    after insert or update or delete on billing.sellers
    for each row execute function audit.log_change('id');

reset role;
