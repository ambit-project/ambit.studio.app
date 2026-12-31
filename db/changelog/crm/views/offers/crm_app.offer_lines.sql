--liquibase formatted sql

--changeset studio:view-crm-app-offer-lines runOnChange:true splitStatements:false stripComments:false
--comment: Lines of offers.
set local role app_owner;

create or replace view crm_app.offer_lines as
select l.id, l.offer_id, l.position, l.description, l.quantity, l.unit_price, l.net
from crm.offer_lines as l;
comment on view crm_app.offer_lines is 'What is in the offers that the person may see. Filter by offerId and sort by position.
    unitPrice and net are without VAT, in the currency of the offer.';

reset role;
