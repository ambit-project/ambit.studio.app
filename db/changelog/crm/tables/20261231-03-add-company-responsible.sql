--liquibase formatted sql

--changeset studio:20261231-03-add-company-responsible splitStatements:false stripComments:false
--comment: Whose company it is, so it is known who sells to it. Companies from before have nobody.
set local role app_owner;

alter table crm.companies
    add column responsible_id uuid;
comment on column crm.companies.responsible_id is
    'A person from auth.users, without a foreign key, because it is another area. Null when nobody has taken the company yet.';
-- The companies of one person, in the order of the list.
create index ix_companies_responsible on crm.companies (responsible_id, name, id);

reset role;

--rollback drop index crm.ix_companies_responsible;
--rollback alter table crm.companies drop column responsible_id;
