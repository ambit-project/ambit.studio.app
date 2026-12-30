--liquibase formatted sql

--changeset studio:trigger-crm-offers-log runOnChange:true splitStatements:false stripComments:false
--comment: The history of offers. Of its lines only the sum, as with invoices.
set local role app_owner;

create or replace trigger offers_log
    after insert or update or delete on crm.offers
    for each row execute function audit.log_change('id', 'created_at', 'created_by', 'sent_at');

reset role;
