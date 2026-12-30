# Ambit Studio

A small CRM and project delivery system that shows one way of building: **the rules live in PostgreSQL**, in views and procedures, and
the API is made from the catalog of the database.

> **Status:** early. Accounts and the whole CRM work: companies, leads, the calendar, the sales report and the
> history of changes. Projects, their services, renewals and clients work too, and so do
> invoices with corrections, payments and profiles with pictures.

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
change it, or the ports, copy `infrastructure/.env.example` to `infrastructure/.env`. In `web/`, `yarn q` is `yarn dev` with this password already set, so `/quicklogin` works.

## Parts

| Part | Role in the database | What it does |
|---|---|---|
| `src/App.Gateway` | `app` | the only way in from outside: pages, signing in, accounts, YARP |
| `src/App.Crm` | `app` | companies, leads, activities |
| `src/App.Delivery` | `app` | projects and their services |
| `src/App.Billing` | `app` | invoices, corrections and payments. Also who is late, on any day |
| `src/Shared/App.SqlContract` | | makes the API from the catalog of the database. [Its rules](src/Shared/App.SqlContract/README.md) |
| `src/Shared/App.Files` | | keeps files in any storage that speaks S3, here [RustFS](https://github.com/rustfs/rustfs) |
| `src/Shared/Studio.Shared` | | the database, sessions, health checks, telemetry, and copying from one service to another |
| `src/Seed` | `app_migrator` | sample data, added with the same procedures as in the application |
| `web` | | the front end in React, which the gateway serves |
| `db` | `app_migrator` | the changelog for Liquibase |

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
- A profile shows where the person is signed in, the last sign-ins with the address and the browser, also the failed ones, and can end any
  of the sessions. Started with Docker on one computer, everybody has the address of the Docker network, because Docker hides the real one.
- The gateway throws away a hash that comes from outside, and accepts changes only from its own pages.

## Pictures

- The browser cuts a square out of the chosen file and makes it small, which also removes where the photo was taken. The gateway reads only
  the header and takes nothing but a JPEG of 256 × 256 pixels.
- The file goes to RustFS under a new key, then the row changes, and the old file is deleted after the commit. A failure in between leaves a
  file that nobody uses, never a row without its file.
- The bucket is closed, and only the gateway reads it. When RustFS is down, only the pictures are missing.

Look at the files on <http://localhost:7516/rustfs/console/>, as `studio` with the key `studio-app512`.

## An API without endpoints

There is no C# for companies or leads. A view, a function or a procedure in the schema `crm_app` is an address of the API, and the client
of the front end is generated from the same catalog. [How it works](docs/how-it-works.md) follows one button from the SQL to the screen, and
shows how to add your own.

[Logic in PostgreSQL](docs/logic-in-postgresql.md) explains the SQL itself, and compares this way of building with EF Core and JPA.

### You do not need the services

The gateway and the three services are a choice of this project, not a condition. One ASP.NET Core application can serve all the schemas:

```csharp
builder.Services.AddSqlContract(options =>
{
    options.Modules.Add(new("crm"));      // the schema crm_app
    options.Modules.Add(new("delivery")); // the schema delivery_app
    options.Modules.Add(new("billing"));  // the schema billing_app
});

app.MapSqlContract().RequireAuthorization();
```

Then there is no YARP, and modules in one database do not need copies of each other's data. For a small team, start this way.

This project is split to show how services share one sign-in and pass changes to each other without a message broker.

## From one service to the other

```mermaid
flowchart LR
  CRM -->|clients| Delivery
  CRM -->|clients with the tax number and address| Billing
  Delivery -->|charges| Billing
```

Winning the first lead of a company makes it a client. The same transaction writes the change to `crm.client_changes`, once for each service
that has a copy. A service looks there every 2 seconds, and takes the change and saves its own copy in one transaction, so nothing is lost or
done twice, and no queue is needed. The way in is one function in `crm_feed` or `delivery_feed`. In C# such a copy is
[three statements](src/App.Billing/Studio.Billing.Api/Copies/ChargeFeed.cs). When something waits for longer than a minute, `/health/ready` of
that service says `Degraded`.

## What a client has to pay for

Finishing work and renewing a service write a row to `delivery.charges` in the same transaction. The same time of a service cannot be
charged twice: the table has an [exclusion constraint](db/changelog/delivery/tables/20261230-02-create-charges.sql) on the range of days.
All monthly services of a month are renewed and charged by
[one statement](db/changelog/delivery/procedures/services/delivery_app.services_renew_monthly.sql).

## Invoices and payments

- A draft is made from everything that waits, one for each client and currency. Two people doing it at once do not make it twice.
- Issuing gives a number without gaps and writes down who sells and who buys. After that a trigger refuses every change, also from the owner
  of the tables. A mistake is put right with a correction.
- Payments cover the invoices that are due first. This is [counted by a query](db/changelog/billing/functions/reports/billing.invoice_balances.sql)
  and never saved, so it cannot be out of date, and it also answers for any day in the past.
- Before a payment is saved, the window shows [which invoices it will cover](db/changelog/billing/functions/reports/billing_app.payment_preview.sql).
  A test compares this with what the payment then does.

An invoice is printed from the browser, which can also save it as a PDF.

This is an example, not a program for real invoices: it does not send them to KSeF.

## Who may do what in the database

- Everything belongs to `app_owner`, which cannot sign in. Only the migrations may act as it.
- The services sign in as `app`. It cannot read or change any table, and gets only views and procedures.
- Whatever is created in `crm_app`, `delivery_app` or `billing_app` is open to the services. Everything else stays closed until its own file opens it.
- None of the roles skips row-level security.

The roles are made by [`roles.sh`](infrastructure/postgres/roles.sh), and [`RolesTests`](src/Database/Studio.Database.Tests/RolesTests.cs) checks them.
[`BoundariesTests`](src/Database/Studio.Database.Tests/BoundariesTests.cs) checks that no area uses the tables of another.

## Develop

Needs the .NET SDK from [`global.json`](global.json), and Docker for the tests, which start their own PostgreSQL and RustFS.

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
yarn e2e      # adds accounts to the running system, and blocks them at the end
```

After a change of the API, in C# or in the database, write its description again with `UPDATE_API=1 dotnet test --solution Studio.slnx`, then run
`yarn api:gen`.

## For Claude Code

The repository has a [skill](.claude/skills/postgres-procedures-views/SKILL.md) that teaches Claude Code to write tables, procedures and views
the way this project does. Open Claude Code in the repository, and it finds the skill by itself. Then ask for something from the table to
the client, for example:

> Let a sales person pin one note of a company, so it is always first. Do it from the database to the generated client, with tests.

To use it in your own project, copy the folder:

```bash
git clone --depth 1 https://github.com/ambit-project/ambit.studio.app /tmp/ambit-studio
mkdir -p .claude/skills
cp -r /tmp/ambit-studio/.claude/skills/postgres-procedures-views .claude/skills/
```

It comes with [a small area to copy](.claude/skills/postgres-procedures-views/templates/README.md): a table with a policy, procedures, a view and the
history of changes. Its database works alone, and a test in this repository installs and uses it.

## License

[MIT](LICENSE)
