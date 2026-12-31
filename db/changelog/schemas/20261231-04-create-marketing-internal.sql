--liquibase formatted sql

--changeset studio:20261231-04-create-marketing-internal splitStatements:false stripComments:false
--comment: What marketing gives to the code of the gateway that works with files. It is not a part of the API.
create schema marketing_internal authorization app_owner;
grant usage on schema marketing_internal to app;

--rollback drop schema marketing_internal;
