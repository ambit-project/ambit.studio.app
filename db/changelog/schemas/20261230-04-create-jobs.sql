--liquibase formatted sql

--changeset studio:20261230-04-create-jobs splitStatements:false stripComments:false
--comment: Work that takes time and talks to something outside of the database. Other areas order it with jobs.task_enqueue, and the
--comment: worker does it through jobs_internal.
create schema jobs authorization app_owner;
create schema jobs_internal authorization app_owner;
grant usage on schema jobs_internal to app;

--rollback drop schema jobs_internal;
--rollback drop schema jobs;
