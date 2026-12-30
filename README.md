# Ambit Studio

A small CRM and project delivery system that shows one way of building: **the rules live in PostgreSQL**, in views and procedures, and
the API is made from the catalog of the database.

> **Status:** early. Accounts and the whole CRM work: companies, leads, the calendar, the sales report and the
> history of changes. Projects and their services are ready in the database and in the API, and their pages come next.

## Run it

Only Docker is needed.

```bash
./start.sh            # the database, the migrations and the services
./start.sh --seed     # the same, with sample people, companies and leads
./start.sh --stop     # stop, the data stays
./start.sh --help     # everything else
```

Then open <http://localhost:7510> and sign in as `admin` with the password `app512`. After `--seed` the page
<http://localhost:7510/quicklogin> signs in as any of the sample people with one click.

This is a demonstration, so it starts without any settings and everybody has the same password, which is also built into the page. To
change it, or the ports, copy `infrastructure/.env.example` to `infrastructure/.env`. For `yarn dev` set `VITE_SIGN_IN_PASSWORD=app512`.

## Parts

| Part | Role in the database | What it does |
|---|---|---|
| `src/App.Gateway` | `studio_gateway` | the only way in from outside: pages, signing in, accounts, YARP |
| `src/App.Crm` | `studio_crm` | companies, leads, activities |
| `src/App.Delivery` | `studio_delivery` | projects and their services |
| `src/Shared/App.SqlContract` | | makes the API from the catalog of the database. [How it works](src/Shared/App.SqlContract/README.md) |
| `src/Shared/Studio.Shared` | | the database, sessions, health checks and telemetry for all three |
| `src/Seed` | `studio_migrator` | sample data, added with the same procedures as in the application |
| `web` | | the front end in React, which the gateway serves |
| `db` | `studio_migrator` | the changelog for Liquibase |

## Sessions

```mermaid
sequenceDiagram
    participant B as Browser
    participant G as Gateway
    participant S as Service
    participant D as PostgreSQL
    B->>G: request with the session cookie
    G->>D: is there a session with this hash?
    G->>S: the same request, with the hash instead of the cookie
    S->>D: who is it, and what may they do?
    S-->>B: answer
```

- The browser has a random token in a cookie that scripts cannot read. The database has only its SHA-256.
- Each service asks the database by itself, so signing out or blocking a person works from the next request, everywhere.
- The gateway throws away a hash that comes from outside, and accepts changes only from its own pages.

## An API without endpoints

There is no C# for companies or leads. A view, a function or a procedure in the schema `crm_app` is an address of the API, and the client
of the front end is generated from the same catalog. A change of a procedure needs only a migration.

## From one service to the other

Winning the first lead of a company makes it a client. The same transaction writes the change to `crm.client_changes`. Delivery looks
there every 2 seconds, and takes the change and saves its own copy in one transaction, so nothing is lost or done twice, and no queue is
needed. The way in is one function in `crm_feed`. When a change waits for longer than a minute, `/health/ready` of delivery says `Degraded`.

## Who may do what in the database

- Tables belong to roles that cannot sign in: `auth_owner`, `crm_owner`, `delivery_owner`, `audit_owner`.
- A service cannot read or change any table. It gets only views and procedures.
- Whatever is created in `crm_app` or `delivery_app` is open to its service. Everything else stays closed until its own file opens it.
- None of the roles skips row-level security.

The roles are made by [`roles.sh`](infrastructure/postgres/roles.sh), and [`RolesTests`](src/Database/Studio.Database.Tests/RolesTests.cs) checks them.

## Develop

Needs the .NET SDK from [`global.json`](global.json), and Docker for the tests, which start their own PostgreSQL.

```bash
dotnet tool restore
dotnet build Studio.slnx
dotnet test --solution Studio.slnx
dotnet csharpier format .
```

The tests of a service are next to it, so after a change in the CRM only `dotnet test --project src/App.Crm/Studio.Crm.Tests` is needed.
`src/Database` tests what concerns the whole database, and `src/System` what needs all the services at once.

The front end needs Node 24. It talks to the system started with `./start.sh`.

```bash
cd web
corepack enable
yarn install
yarn dev      # http://localhost:5173
yarn check
yarn test
yarn e2e      # adds accounts to the running system
```

After a change of the API, in C# or in the database, write its description again with `UPDATE_API=1 dotnet test --solution Studio.slnx`, then run
`yarn api:gen`.

## License

[MIT](LICENSE)
