--liquibase formatted sql

--changeset studio:20261231-04-add-lead-search splitStatements:false stripComments:false
--comment: The text to find a lead by, in a table without a policy, because a protected one cannot use a trigram index.
set local role app_owner;

create table crm.lead_search (
    lead_id      uuid         primary key references crm.leads (id) on delete cascade,
    company_id   uuid         not null,
    title        varchar(200) not null,
    company_name varchar(200) not null,
    -- One text, because "or" between columns of two tables would use neither of their indexes.
    search_text  text         not null generated always as (title || E'\n' || company_name) stored
);
comment on table crm.lead_search is
    'Has texts of all leads, so nobody reads it without crm.leads, whose policy decides who sees them. Written only by triggers.';
create index ix_lead_search_company on crm.lead_search (company_id);
create index ix_lead_search_text on crm.lead_search using gin (search_text extensions.gin_trgm_ops);

-- The newest leads of one person, without going through those of others.
create index ix_leads_owner_created on crm.leads (owner_id, created_at desc, id desc);

reset role;

--rollback drop index crm.ix_leads_owner_created;
--rollback drop table crm.lead_search;
