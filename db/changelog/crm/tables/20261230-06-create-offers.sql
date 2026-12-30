--liquibase formatted sql

--changeset studio:20261230-06-create-offers splitStatements:false stripComments:false
--comment: Offers of leads. Whoever sees a lead, sees its offers.
set local role app_owner;

create table crm.offers (
    id            uuid          primary key default uuidv7(),
    lead_id       uuid          not null references crm.leads (id),
    number        varchar(20)   not null constraint ux_offers_number unique,
    currency_code varchar(3)    not null,
    valid_until   date          not null,
    status        varchar(20)   not null default 'draft',
    net           numeric(19,2) not null default 0,
    lost_reason   varchar(500),
    sent_at       timestamptz,
    created_at    timestamptz   not null default now(),
    created_by    uuid          not null,
    constraint ck_offers_currency check (currency_code in ('PLN', 'EUR', 'USD')),
    constraint ck_offers_status check (status in ('draft', 'approved', 'sent', 'won', 'lost')),
    constraint ck_offers_net check (net >= 0 and (status = 'draft' or net > 0)),
    constraint ck_offers_lost_reason check ((status = 'lost') = (lost_reason is not null)),
    constraint ck_offers_sent check ((status in ('sent', 'won', 'lost')) = (sent_at is not null))
);
comment on column crm.offers.currency_code is 'Of the lead when the offer was made.';
comment on column crm.offers.status is
    'An offer that is out of date is counted from valid_until when somebody asks, so nothing has to run at midnight.';
create index ix_offers_lead on crm.offers (lead_id, id);
create index ix_offers_created on crm.offers (created_at desc, id);
create unique index ux_offers_one_won on crm.offers (lead_id) where status = 'won';

create table crm.offer_lines (
    id          uuid          primary key default uuidv7(),
    offer_id    uuid          not null references crm.offers (id) on delete cascade,
    position    integer       not null,
    description varchar(500)  not null,
    quantity    numeric(12,3) not null,
    unit_price  numeric(19,4) not null,
    net         numeric(19,2) not null generated always as (round(quantity * unit_price, 2)) stored,
    constraint ux_offer_lines_position unique (offer_id, position),
    constraint ck_offer_lines_quantity check (quantity > 0),
    constraint ck_offer_lines_unit_price check (unit_price >= 0)
);

create table crm.offer_numbers (
    year        integer primary key,
    last_number integer not null
);
comment on table crm.offer_numbers is 'A number of a deleted draft is not used again, so numbers may have gaps, unlike those of invoices.';

alter table crm.offers enable row level security;
alter table crm.offers force row level security;
create policy offers_visible on crm.offers
    using (exists (select from crm.leads as l where l.id = lead_id))
    with check (true);

alter table crm.offer_lines enable row level security;
alter table crm.offer_lines force row level security;
create policy offer_lines_visible on crm.offer_lines
    using (exists (select from crm.offers as o where o.id = offer_id))
    with check (true);

reset role;

--rollback drop table crm.offer_numbers;
--rollback drop table crm.offer_lines;
--rollback drop table crm.offers;
