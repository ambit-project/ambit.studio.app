--liquibase formatted sql

--changeset studio:20261230-02-create-invoices splitStatements:false stripComments:false
--comment: Invoices with their corrections. A draft is an invoice without a number. With a number it never changes.
set local role billing_owner;

create table billing.sellers (
    id           uuid         primary key default uuidv7(),
    name         varchar(200) not null,
    tax_id       varchar(10)  not null,
    address      varchar(300) not null,
    bank_account varchar(34)  not null,
    constraint ck_sellers_tax_id check (tax_id ~ '^[0-9]{10}$')
);
comment on table billing.sellers is 'Our own company, so at most one row.';
create unique index ux_sellers_one on billing.sellers ((true));

create table billing.client_terms (
    client_id    uuid    primary key references billing.clients (id),
    payment_days integer not null,
    constraint ck_client_terms_payment_days check (payment_days between 0 and 120)
);
comment on table billing.client_terms is 'Apart from the clients, which are only a copy. Without a row it is 14 days.';

create table billing.skipped_charges (
    charge_id  uuid         primary key references billing.charges (id),
    reason     varchar(300) not null,
    actor_id   uuid         not null,
    created_at timestamptz  not null default now()
);
comment on table billing.skipped_charges is 'What will not be invoiced. Apart from the charges, which are only a copy.';

create table billing.vat_rates (
    code     varchar(5)    primary key,
    name     varchar(100)  not null,
    rate     numeric(5, 4) not null,
    position integer       not null
);
comment on table billing.vat_rates is 'A rate never changes, because issued invoices use it. A new rate is a new row.';
insert into billing.vat_rates (code, name, rate, position) values
    ('23', '23%', 0.23, 1),
    ('8', '8%', 0.08, 2),
    ('5', '5%', 0.05, 3),
    ('0', '0%', 0, 4),
    ('np', 'Not subject to VAT', 0, 5);

create table billing.invoices (
    id                   uuid           primary key default uuidv7(),
    kind                 varchar(20)    not null default 'invoice',
    client_id            uuid           not null references billing.clients (id),
    currency_code        varchar(3)     not null,
    corrected_invoice_id uuid           references billing.invoices (id),
    reason               varchar(300),
    net                  numeric(19, 2) not null default 0,
    vat                  numeric(19, 2) not null default 0,
    gross                numeric(19, 2) not null generated always as (net + vat) stored,
    number               varchar(20)    constraint ux_invoices_number unique,
    issued_on            date,
    due_on               date,
    issued_by            uuid,
    buyer_name           varchar(200),
    buyer_tax_id         varchar(20),
    buyer_address        varchar(300),
    buyer_country_code   varchar(2),
    seller_name          varchar(200),
    seller_tax_id        varchar(10),
    seller_address       varchar(300),
    seller_bank_account  varchar(34),
    created_at           timestamptz    not null default now(),
    created_by           uuid           not null,
    constraint ck_invoices_kind check (kind in ('invoice', 'correction')),
    constraint ck_invoices_currency check (currency_code in ('PLN', 'EUR', 'USD')),
    constraint ck_invoices_correction check (
        num_nonnulls(corrected_invoice_id, reason) = case kind when 'correction' then 2 else 0 end),
    constraint ck_invoices_issued check (num_nonnulls(number, issued_on, issued_by, buyer_name, seller_name) in (0, 5)),
    constraint ck_invoices_due check ((due_on is not null) = (number is not null and kind = 'invoice')),
    constraint ck_invoices_amount check (number is null or kind = 'correction' or net + vat > 0)
);
comment on column billing.invoices.net is 'Of a correction: the difference, also below zero.';
comment on column billing.invoices.corrected_invoice_id is 'Always the first invoice, also when it was already corrected.';
comment on column billing.invoices.buyer_name is
    'The buyer and the seller are written when it is issued, so a new address does not change old invoices.';
create unique index ux_invoices_one_correction on billing.invoices (corrected_invoice_id) where number is null;
create index ix_invoices_corrected on billing.invoices (corrected_invoice_id) where corrected_invoice_id is not null;
create index ix_invoices_client on billing.invoices (client_id, currency_code, due_on, id);
create index ix_invoices_issued on billing.invoices (issued_on desc, id);

create table billing.invoice_lines (
    id                uuid           primary key default uuidv7(),
    invoice_id        uuid           not null references billing.invoices (id) on delete cascade,
    position          integer        not null,
    charge_id         uuid           constraint ux_invoice_lines_charge unique references billing.charges (id),
    corrected_line_id uuid           references billing.invoice_lines (id),
    description       varchar(500)   not null,
    quantity          numeric(12, 3) not null,
    unit_price        numeric(19, 4) not null,
    vat_code          varchar(5)     not null references billing.vat_rates (code),
    net               numeric(19, 2) not null,
    constraint ux_invoice_lines_position unique (invoice_id, position),
    constraint ck_invoice_lines_quantity check (quantity >= 0),
    constraint ck_invoice_lines_unit_price check (unit_price >= 0)
);
comment on column billing.invoice_lines.charge_id is 'So a charge is on at most one invoice. Null for a line that somebody has added.';
comment on column billing.invoice_lines.quantity is
    'Of a correction: the right quantity. The same with the price. Only net is the difference.';
create index ix_invoice_lines_corrected on billing.invoice_lines (corrected_line_id) where corrected_line_id is not null;

create table billing.invoice_vat (
    invoice_id uuid           not null references billing.invoices (id) on delete cascade,
    vat_code   varchar(5)     not null references billing.vat_rates (code),
    net        numeric(19, 2) not null,
    vat        numeric(19, 2) not null,
    primary key (invoice_id, vat_code)
);
comment on table billing.invoice_vat is 'Net and VAT of each rate. VAT is counted from the sum and rounded once, not in each line.';

create table billing.invoice_numbers (
    series         varchar(5) primary key,
    year           integer    not null,
    last_number    integer    not null,
    last_issued_on date       not null
);
comment on table billing.invoice_numbers is
    'One row for each series, also when a new year begins, so everybody who issues waits in one queue and dates never go back.';

create table billing.payments (
    id               uuid           primary key default uuidv7(),
    client_id        uuid           not null references billing.clients (id),
    received_on      date           not null,
    amount           numeric(19, 2) not null,
    currency_code    varchar(3)     not null,
    title            varchar(200),
    withdrawn_at     timestamptz,
    withdrawn_reason varchar(300),
    created_at       timestamptz    not null default now(),
    created_by       uuid           not null,
    constraint ck_payments_amount check (amount > 0),
    constraint ck_payments_currency check (currency_code in ('PLN', 'EUR', 'USD')),
    constraint ck_payments_withdrawn check ((withdrawn_at is null) = (withdrawn_reason is null))
);
comment on table billing.payments is
    'Which invoices a payment covers is counted when somebody asks, and never saved, so it cannot be out of date.';
create index ix_payments_client on billing.payments (client_id, currency_code, received_on) where withdrawn_at is null;
create index ix_payments_received on billing.payments (received_on desc, id);

reset role;

--rollback drop table billing.payments;
--rollback drop table billing.invoice_numbers;
--rollback drop table billing.invoice_vat;
--rollback drop table billing.invoice_lines;
--rollback drop table billing.invoices;
--rollback drop table billing.vat_rates;
--rollback drop table billing.skipped_charges;
--rollback drop table billing.client_terms;
--rollback drop table billing.sellers;
