--liquibase formatted sql

--changeset studio:20261231-03-add-marketing-file-task splitStatements:false stripComments:false
--comment: A deleted file of a request goes from the storage a moment later, because the storage cannot take part in a transaction.
set local role app_owner;

insert into jobs.task_kinds (code, name, queue) values
    ('marketing_file_delete', 'Delete a file of a marketing request', 'studio.documents');

reset role;

--rollback delete from jobs.task_kinds where code = 'marketing_file_delete';
