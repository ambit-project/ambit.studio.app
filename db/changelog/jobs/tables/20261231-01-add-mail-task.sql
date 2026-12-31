--liquibase formatted sql

--changeset studio:20261231-01-add-mail-task splitStatements:false stripComments:false
--comment: Offers go to clients by mail.
set local role app_owner;

insert into jobs.task_kinds (code, name, queue) values ('offer_mail', 'Send an offer by mail', 'studio.mail');

reset role;

--rollback delete from jobs.task_kinds where code = 'offer_mail';
