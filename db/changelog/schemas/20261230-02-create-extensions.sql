--liquibase formatted sql

--changeset studio:20261230-02-create-extensions splitStatements:false stripComments:false
--comment: pg_trgm makes an index usable for ILIKE '%phrase%'.
create schema extensions;
create extension pg_trgm with schema extensions;
grant usage on schema extensions to crm_owner, delivery_owner;

--rollback drop extension pg_trgm;
--rollback drop schema extensions;
