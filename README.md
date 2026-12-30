# Ambit Studio

A small CRM and project delivery system that shows one way of building: **the rules live in PostgreSQL**, in views and procedures, and
the API is made from the catalog of the database.

> **Status:** early. The skeleton works: the database with its roles, three services and tests. Features come next.

## Run it

Only Docker is needed.

```bash
./start.sh            # the database, the migrations and the services
./start.sh --stop     # stop, the data stays
./start.sh --help     # everything else
```

Then ask <http://localhost:7510/health/ready>. The first start creates `infrastructure/.env` with passwords for local use only.

## Parts

| Part | Role in the database | What it does |
|---|---|---|
| `src/Studio.Gateway` | `studio_gateway` | the only way in from outside |
| `src/Studio.Crm.Api` | `studio_crm` | companies, leads, activities |
| `src/Studio.Delivery.Api` | `studio_delivery` | projects and their services |
| `src/Studio.Shared` | | the database, health checks and telemetry for all three |
| `db` | `studio_migrator` | the changelog for Liquibase |

## Who may do what in the database

- Tables belong to roles that cannot sign in: `auth_owner`, `crm_owner`, `delivery_owner`, `audit_owner`.
- A service cannot read or change any table. It gets only views and procedures.
- Whatever is created in `crm_app` or `delivery_app` is open to its service. Everything else stays closed until its own file opens it.
- None of the roles skips row-level security.

The roles are made by [`roles.sh`](infrastructure/postgres/roles.sh), and [`RolesTests`](tests/Studio.Database.Tests/RolesTests.cs) checks them.

## Develop

Needs the .NET SDK from [`global.json`](global.json), and Docker for the tests, which start their own PostgreSQL.

```bash
dotnet tool restore
dotnet build Studio.slnx
dotnet test --solution Studio.slnx
dotnet csharpier format .
```

## License

[MIT](LICENSE)
