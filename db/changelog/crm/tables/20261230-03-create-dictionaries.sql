--liquibase formatted sql

--changeset studio:20261230-03-create-dictionaries splitStatements:false stripComments:false
--comment: The country, the industry and the size of a company. The code never changes, the name is only for showing.
set local role crm_owner;

create table crm.countries (
    code      varchar(2)  primary key,
    name      varchar(100) not null unique,
    position  integer      not null,
    is_active boolean      not null default true,
    constraint ck_countries_code check (code ~ '^[A-Z]{2}$')
);
comment on column crm.countries.code is 'ISO 3166-1 alpha-2.';
create table crm.industries (
    code      varchar(40)  primary key,
    name      varchar(100) not null unique,
    position  integer      not null,
    is_active boolean      not null default true,
    constraint ck_industries_code check (code ~ '^[a-z0-9_]+$')
);
create table crm.company_sizes (
    code      varchar(40)  primary key,
    name      varchar(100) not null unique,
    position  integer      not null,
    is_active boolean      not null default true,
    constraint ck_company_sizes_code check (code ~ '^[a-z0-9_]+$')
);
comment on table crm.company_sizes is 'By the number of people who work there. The ranges do not overlap.';

-- Poland is first on the list, the others are in the order of names.
insert into crm.countries (code, name, position) values
    ('AT', 'Austria', 1),
    ('BE', 'Belgium', 1),
    ('BG', 'Bulgaria', 1),
    ('HR', 'Croatia', 1),
    ('CY', 'Cyprus', 1),
    ('CZ', 'Czechia', 1),
    ('DK', 'Denmark', 1),
    ('EE', 'Estonia', 1),
    ('FI', 'Finland', 1),
    ('FR', 'France', 1),
    ('DE', 'Germany', 1),
    ('GR', 'Greece', 1),
    ('HU', 'Hungary', 1),
    ('IS', 'Iceland', 1),
    ('IE', 'Ireland', 1),
    ('IT', 'Italy', 1),
    ('LV', 'Latvia', 1),
    ('LI', 'Liechtenstein', 1),
    ('LT', 'Lithuania', 1),
    ('LU', 'Luxembourg', 1),
    ('MT', 'Malta', 1),
    ('NL', 'Netherlands', 1),
    ('NO', 'Norway', 1),
    ('PL', 'Poland', 0),
    ('PT', 'Portugal', 1),
    ('RO', 'Romania', 1),
    ('SK', 'Slovakia', 1),
    ('SI', 'Slovenia', 1),
    ('ES', 'Spain', 1),
    ('SE', 'Sweden', 1),
    ('CH', 'Switzerland', 1),
    ('UA', 'Ukraine', 1),
    ('GB', 'United Kingdom', 1),
    ('US', 'United States', 1);
insert into crm.industries (code, name, position) values
    ('manufacturing', 'Manufacturing', 1),
    ('construction', 'Construction', 2),
    ('retail', 'Retail', 3),
    ('wholesale', 'Wholesale', 4),
    ('transport', 'Transport', 5),
    ('food', 'Food', 6),
    ('hospitality', 'Hospitality', 7),
    ('health', 'Health', 8),
    ('education', 'Education', 9),
    ('finance', 'Finance', 10),
    ('legal', 'Legal', 11),
    ('it', 'IT', 12),
    ('media', 'Media', 13),
    ('agriculture', 'Agriculture', 14),
    ('public_sector', 'Public sector', 15),
    ('other', 'Other', 16);
insert into crm.company_sizes (code, name, position) values
    ('employees_0_10', '0–10', 1),
    ('employees_11_50', '11–50', 2),
    ('employees_51_100', '51–100', 3),
    ('employees_over_100', 'over 100', 4);

-- Made again by their own files, with the new columns and parameters. Without this the procedures would have two versions.
drop view if exists crm_app.companies;
drop view if exists crm_app.clients;
drop procedure if exists crm_app.company_create(text, out uuid, text, text, text, text);
drop procedure if exists crm_app.company_update(uuid, text, inout bigint, text, text, text, text);
drop function if exists crm.clean_tax_id(text);

drop index crm.ux_companies_tax_id;
alter table crm.companies
    drop constraint ck_companies_tax_id,
    alter column tax_id type varchar(20),
    add column country_code varchar(2) not null default 'PL' references crm.countries (code),
    add column industry_code varchar(40) references crm.industries (code),
    add column size_code varchar(40) references crm.company_sizes (code),
    add constraint ck_companies_tax_id check (
        tax_id ~ '^[0-9A-Z]{2,20}$' and (country_code <> 'PL' or tax_id ~ '^[0-9]{10}$')
    );
comment on column crm.companies.tax_id is 'Digits and letters without separators. For Poland it is the NIP.';
create unique index ux_companies_tax_id on crm.companies (country_code, tax_id) where tax_id is not null;

reset role;

--rollback alter table crm.companies drop constraint ck_companies_tax_id, drop column country_code, drop column industry_code, drop column size_code;
--rollback alter table crm.companies add constraint ck_companies_tax_id check (tax_id ~ '^[0-9]{10}$');
--rollback create unique index ux_companies_tax_id on crm.companies (tax_id) where tax_id is not null;
--rollback drop table crm.countries;
--rollback drop table crm.industries;
--rollback drop table crm.company_sizes;
