--liquibase formatted sql

--changeset studio:20261231-06-add-source-of-change splitStatements:false stripComments:false
--comment: Whether a person changed it on a page or an agent did it for them.
set local role app_owner;

alter table audit.change_log
    add column source varchar(20),
    add constraint ck_change_log_source check (source in ('agent'));
comment on column audit.change_log.source is 'agent when an agent did it on behalf of the person. Null for the person.';

reset role;

--rollback alter table audit.change_log drop column source;
