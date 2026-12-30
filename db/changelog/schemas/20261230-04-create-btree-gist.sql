--liquibase formatted sql

--changeset studio:20261230-04-create-btree-gist splitStatements:false stripComments:false
--comment: btree_gist lets one constraint compare an identifier with "=" and a range of days with "overlaps".
create extension btree_gist with schema extensions;

--rollback drop extension btree_gist;
