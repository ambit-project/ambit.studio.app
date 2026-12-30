--liquibase formatted sql

--changeset studio:20261230-02-add-offer-tasks splitStatements:false stripComments:false
--comment: What the CRM orders about files. The file is deleted by a task, because the storage cannot take part in a transaction.
set local role app_owner;

insert into jobs.task_kinds (code, name, queue) values
    ('offer_pdf', 'Draw an offer as PDF', 'studio.documents'),
    ('offer_file_delete', 'Delete the PDF of an offer', 'studio.documents'),
    ('company_logo_delete', 'Delete an old logo of a company', 'studio.documents');

-- For whoever asks what happened with the work about one thing.
create index ix_tasks_subject on jobs.tasks (subject_id, kind);

reset role;

--rollback drop index jobs.ix_tasks_subject;
--rollback delete from jobs.task_kinds where code in ('offer_pdf', 'offer_file_delete', 'company_logo_delete');
