--liquibase formatted sql

--changeset studio:20270101-01-create-orders splitStatements:false stripComments:false
--comment: Orders of customers. A person sees their own, and who has shop.all sees all of them.
set local role app_owner;

create table shop.orders (
    id            uuid          primary key default uuidv7(),
    customer_name varchar(200)  not null,
    owner_id      uuid          not null,
    net_price     numeric(19,4) not null,
    currency_code varchar(3)    not null,
    status        varchar(20)   not null default 'new',
    shipped_at    timestamptz,
    created_at    timestamptz   not null default now(),
    constraint ck_orders_customer_name check (customer_name = btrim(customer_name) and customer_name <> ''),
    constraint ck_orders_net_price check (net_price > 0),
    constraint ck_orders_currency_code check (currency_code in ('PLN', 'EUR', 'USD')),
    constraint ck_orders_status check (status in ('new', 'shipped')),
    -- Both or neither.
    constraint ck_orders_shipped check ((status = 'shipped') = (shipped_at is not null))
);
comment on column shop.orders.owner_id is 'A person. Without a foreign key, because accounts belong to another area.';
create index ix_orders_owner on shop.orders (owner_id, id);

-- Views and procedures run as the owner, so the policy has to apply to the owner too. A function in brackets with select
-- is called once for a query, not once for a row.
alter table shop.orders enable row level security;
alter table shop.orders force row level security;
create policy orders_visible on shop.orders
    using (owner_id = (select auth_internal.actor_id()) or (select auth_internal.has_permission('shop.all')))
    with check (true);

reset role;

--rollback drop table shop.orders;
