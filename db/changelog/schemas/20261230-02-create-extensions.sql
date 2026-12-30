--liquibase formatted sql

--changeset studio:20261230-02-create-extensions splitStatements:false stripComments:false
--comment: pg_trgm makes an index usable for ILIKE '%phrase%'. btree_gist lets one constraint compare an identifier with "="
--comment: and a range of days with "overlaps".
create schema extensions;
create extension pg_trgm with schema extensions;
create extension btree_gist with schema extensions;
grant usage on schema extensions to app_owner;

--rollback drop extension btree_gist;
--rollback drop extension pg_trgm;
--rollback drop schema extensions;
