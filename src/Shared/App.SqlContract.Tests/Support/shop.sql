-- Everything that a contract can have, in one small shop.
create role shop_owner nologin;
create role shop login password 'test';
create schema shop authorization shop_owner;
create schema shop_app authorization shop_owner;
grant usage on schema shop_app to shop;
alter default privileges for role shop_owner in schema shop_app grant select on tables to shop;
alter default privileges for role shop_owner in schema shop_app grant execute on routines to shop;
set role shop_owner;

create domain shop.code as varchar(10);

create table shop.products (
    id uuid primary key default uuidv7(),
    name varchar(200) not null,
    code shop.code not null unique,
    price numeric(10, 2) not null check (price >= 0),
    stock integer not null default 0,
    is_sold boolean not null default true,
    available_from date,
    tags text[] not null default '{}',
    details jsonb,
    changed_at timestamptz not null default now(),
    description text
);

create table shop.lines (product_id uuid not null references shop.products, quantity integer not null, note varchar(50));

create view shop_app.products as
select p.id, p.name, p.code, p.price, p.stock, p.is_sold, p.available_from, p.tags, p.details, p.changed_at, p.description,
       upper(p.name) as loud_name, p.xmin::text::bigint as row_version
from shop.products p;
comment on view shop_app.products is '@tool Everything that the shop sells.
    Find one by its code.';
comment on column shop_app.products.name is '@search @contains';
comment on column shop_app.products.code is '@search';

-- Without an identifier, and with a column that an outer join can empty.
create view shop_app.product_lines as
select p.code, p.name, l.quantity from shop.products p left join shop.lines l on l.product_id = p.id;

create function shop_app.cheaper_than(p_price numeric, p_name text default 'none')
    returns table (code varchar, price numeric, asked_by text, was_named text)
    language sql stable security definer set search_path = pg_catalog, pg_temp
as $$
    select p.code, p.price, current_setting('app.actor_id'), p_name from shop.products p where p.price < p_price order by p.price
$$;

comment on function shop_app.cheaper_than is 'Only for people.';

create procedure shop_app.product_create(
    p_name text, p_code text, p_price numeric, out p_id uuid, p_tags text[] default '{}', p_available_from date default null,
    p_details jsonb default null)
    language plpgsql security definer set search_path = pg_catalog, pg_temp
as $$
begin
    if p_name is null then
        raise exception 'Enter the name.' using errcode = 'U1001', column = 'name';
    end if;
    if p_name = 'forbidden' then
        raise exception 'You may not sell this.' using errcode = 'U1301';
    end if;
    insert into shop.products (name, code, price, tags, available_from, details)
    values (p_name, p_code, p_price, p_tags, p_available_from, p_details) returning id into p_id;
end
$$;

create procedure shop_app.product_change_price(p_id uuid, p_price numeric, inout p_row_version bigint)
    language plpgsql security definer set search_path = pg_catalog, pg_temp
as $$
declare
    v_version bigint;
begin
    select p.xmin::text::bigint into v_version from shop.products p where p.id = p_id for update;
    if not found then
        raise exception 'There is no such product.' using errcode = 'U1401';
    end if;
    if v_version is distinct from p_row_version then
        raise exception 'Somebody has changed it.' using errcode = 'U1901', column = 'price_now';
    end if;
    update shop.products p set price = p_price where p.id = p_id returning p.xmin::text::bigint into p_row_version;
end
$$;

comment on procedure shop_app.product_change_price is '@tool Changes the price. Send the rowVersion that you have read.';

create type shop_app.line as (code varchar(10), quantity integer, note text);

create procedure shop_app.lines_add(p_lines shop_app.line[], p_first shop_app.line default null)
    language plpgsql security definer set search_path = pg_catalog, pg_temp
as $$
begin
    insert into shop.lines (product_id, quantity, note)
    select p.id, l.quantity, l.note
    from unnest(p_lines || case when p_first is null then '{}' else array[p_first] end) l
    join shop.products p on p.code = l.code;
end
$$;

create procedure shop_app.fail(p_state text)
    language plpgsql security definer set search_path = pg_catalog, pg_temp
as $$
begin
    raise exception 'A secret of the database.' using errcode = p_state;
end
$$;

reset role;
