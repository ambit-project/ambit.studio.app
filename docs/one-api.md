# One API, without the gateway and the services

Ambit Studio has a gateway and three services. That is a choice of the example, not a condition. Here is the smallest version: one
ASP.NET Core application, one schema with tables, one schema that is the API. You need the .NET 11 SDK and Docker.

## 1. Copy the library

It is a folder and not a package, so you can read it and change it.

```bash
mkdir shop && cd shop
git clone --depth 1 https://github.com/ambit-project/ambit.studio.app /tmp/ambit-studio
cp -r /tmp/ambit-studio/src/Shared/App.SqlContract .
```

The library takes its version of .NET and of Npgsql from the folder above it, so add two files there.

`Directory.Build.props`:

```xml
<Project>
    <PropertyGroup>
        <TargetFramework>net11.0</TargetFramework>
        <Nullable>enable</Nullable>
        <ImplicitUsings>enable</ImplicitUsings>
    </PropertyGroup>
</Project>
```

`Directory.Packages.props`:

```xml
<Project>
    <PropertyGroup>
        <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
    </PropertyGroup>
    <ItemGroup>
        <PackageVersion Include="Npgsql" Version="11.0.0" />
    </ItemGroup>
</Project>
```

Then the application:

```bash
dotnet new web -o Shop.Api
dotnet add Shop.Api reference App.SqlContract
dotnet add Shop.Api package Microsoft.AspNetCore.Authentication.JwtBearer
```

## 2. The database

`shop.sql`:

```sql
-- The owner cannot sign in. The service can, and has no right to any table.
create role shop_owner nologin;
create role shop_api login password 'only-for-this-example';

create schema shop authorization shop_owner;
create schema shop_app authorization shop_owner;
grant usage on schema shop_app to shop_api;
alter default privileges for role shop_owner revoke execute on routines from public;
alter default privileges for role shop_owner in schema shop_app grant select on tables to shop_api;
alter default privileges for role shop_owner in schema shop_app grant execute on routines to shop_api;

set role shop_owner;

create table shop.products (
    id         uuid          primary key default uuidv7(),
    name       varchar(100)  not null unique,
    price      numeric(19,4) not null check (price > 0),
    created_by text          not null
);

create view shop_app.products as
select p.id, p.name, p.price, p.created_by from shop.products as p;

create procedure shop_app.product_create(p_name text, p_price numeric, out p_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    -- The person who asks. The library sets it from the token.
    v_actor_id text := current_setting('app.actor_id');
begin
    if p_price is null or p_price <= 0 then
        raise exception 'Enter a price above zero.' using errcode = 'U1001', column = 'price';
    end if;
    if exists (select from shop.products as p where p.name = p_name) then
        raise exception 'There is already a product with this name.' using errcode = 'U1902', column = 'name';
    end if;
    insert into shop.products (name, price, created_by) values (p_name, p_price, v_actor_id) returning id into p_id;
end
$$;
```

```bash
docker run -d --name shop-postgres -e POSTGRES_PASSWORD=postgres -p 7650:5432 postgres:18.7
until docker exec shop-postgres pg_isready -h localhost -U postgres; do sleep 1; done
docker exec -i shop-postgres psql -U postgres -v ON_ERROR_STOP=1 < shop.sql
```

## 3. The whole application

`Shop.Api/Program.cs`:

```csharp
using App.SqlContract;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(builder.Configuration.GetConnectionString("Shop")!));
builder.Services.AddAuthentication().AddJwtBearer();
builder.Services.AddAuthorization();
builder.Services.AddSqlContract(options => options.Modules.Add(new("shop"))); // the schema shop_app

var app = builder.Build();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapSqlContract().RequireAuthorization();
app.MapSqlContractDescription("/openapi/shop.json");

app.Run();
```

Signing in is yours. Any scheme will do, as long as it gives the person an identifier. `dotnet user-jwts` makes tokens for your own computer:

```bash
export ConnectionStrings__Shop="Host=localhost;Port=7650;Database=postgres;Username=shop_api;Password=only-for-this-example"
TOKEN=$(dotnet user-jwts create --project Shop.Api --name anna --output token)
dotnet run --project Shop.Api --urls http://localhost:7651
```

## 4. Call it

In another terminal, with the same `TOKEN`:

```bash
curl -s http://localhost:7651/api/shop/product-create -H "Authorization: Bearer $TOKEN" --json '{"name": "Pen", "price": 2.5}'
curl -s "http://localhost:7651/api/shop/products?nameIn=Pen&priceFrom=2&sort=price" -H "Authorization: Bearer $TOKEN"
curl -s http://localhost:7651/api/shop/product-create -H "Authorization: Bearer $TOKEN" --json '{"name": "Cup", "price": 0}'
```

The answers, without the parts that are of no interest here:

```json
{"id":"01a2c81b-6bd5-72af-a4c4-90d31be54d68"}
{"items":[{"id":"01a2c81b-…","name":"Pen","price":2.5000,"createdBy":"anna"}],"hasMore":false,"next":null}
{"status":400,"detail":"Enter a price above zero.","dbError":"U1001","errors":{"price":["Enter a price above zero."]}}
```

`nameIn`, `priceFrom` and `sort` are not written anywhere. They come from the columns of the view.

The code decides about the status: `U13xx` is 403, `U14xx` 404, `U19xx` 409 and any other `U1xxx` 400. The description for a generator of
clients, such as orval or Kiota, is at `/openapi/shop.json`.

## 5. The next module

Two schemas and one line:

```csharp
builder.Services.AddSqlContract(options =>
{
    options.Modules.Add(new("shop"));    // the schema shop_app
    options.Modules.Add(new("billing")); // the schema billing_app
});
```

A new view or procedure needs no line at all. The application reads the catalog when it starts.

## 6. When to divide it

One application is enough for most teams. Modules in one database read each other's views, so there is nothing to copy. Divide it when
parts have to be released or started apart, or when separate teams own them. Ambit Studio is divided only to show how services then share
one sign-in and [pass changes to each other](logic-in-postgresql.md#a-queue-without-a-broker).

Before you build something real, add migrations instead of one file, a permission for each procedure, and tests.
[The skill for Claude Code](../.claude/skills/postgres-procedures-views/SKILL.md) has the rules, and its
[templates](../.claude/skills/postgres-procedures-views/templates/README.md) are a small area with all of this.

The tests of the library use [the same kind of application](../src/Shared/App.SqlContract.Tests/Support/Shop.cs), with
[more kinds of objects](../src/Shared/App.SqlContract.Tests/Support/shop.sql).
