--liquibase formatted sql

--changeset studio:view-crm-app-offer-lines runOnChange:true splitStatements:false stripComments:false
--comment: Lines of offers.
set local role app_owner;

create or replace view crm_app.offer_lines as
select l.id, l.offer_id, l.position, l.description, l.quantity, l.unit_price, l.net
from crm.offer_lines as l;

reset role;
