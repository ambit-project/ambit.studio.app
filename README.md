<div align="center">

<img src="web/public/favicon.svg" width="64" alt="" />

# Ambit Studio

**Write a view or a procedure in PostgreSQL.<br />Get the endpoint, the OpenAPI description and the TypeScript client.**

No controllers, DTOs or mappings. C# is only where it is needed.<br />
Ambit Studio, a small CRM with offers, projects and invoices, is the example.

![PostgreSQL 18](https://img.shields.io/badge/PostgreSQL-18-4169E1?logo=postgresql&logoColor=white)
![.NET 11](https://img.shields.io/badge/.NET-11-512BD4?logo=dotnet&logoColor=white)
![React 19](https://img.shields.io/badge/React-19-20232A?logo=react&logoColor=61DAFB)
![License: MIT](https://img.shields.io/badge/license-MIT-green)

[Run it](#run-it) · [How it works](docs/how-it-works.md) · [Use it in your project](#use-it-in-your-project) · [When not to use it](#when-not-to-use-it)

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/screens/home-dark.png" />
  <img src="docs/screens/home-light.png" alt="The home page of the CRM: won sales by month, the pipeline and tasks" />
</picture>

<sub>The home page of the example. Every number on it comes from a view or a function.</sub>

</div>

## From SQL to an endpoint

**A view is a list.** This is [the whole of it](db/changelog/crm/views/companies/crm_app.contacts.sql):

```sql
create or replace view crm_app.contacts as
select k.id, k.company_id, k.name, k.position, k.phone, k.email,
       k.xmin::text::bigint as row_version
from crm.contacts as k;
```

```http
GET /api/crm/contacts?companyId=…&sort=name
```

```ts
crmContactsList({ companyId, sort: "name" }); // typed, from the generated client
```

The filters, the sorting and the pages come from the columns.

**A procedure is an operation.** This one [wins a lead](db/changelog/crm/procedures/leads/crm_app.lead_win.sql), here without the part that
makes the company a client:

```sql
create or replace procedure crm_app.lead_win(p_id uuid, inout p_row_version bigint)
…
begin
    perform auth_internal.require_permission('leads.manage');
    v_lead := crm.open_lead_lock(p_id, p_row_version);
    p_row_version := crm.lead_move(v_lead, 'won');
    …
end
```

```http
POST /api/crm/lead-win   { "id": "…", "rowVersion": 1234 }
```

```ts
crmLeadWin({ id, rowVersion });
```

## How it works

```mermaid
flowchart LR
  SQL["a view, a function or a procedure<br/>in an SQL file"] -->|Liquibase| DB[("PostgreSQL")]
  DB -->|catalog| LIB["App.SqlContract<br/>in ASP.NET Core"]
  LIB --> API["endpoints"]
  LIB --> DOC["OpenAPI"]
  DOC -->|orval| TS["TypeScript client"]
```

When the service starts, it reads from the catalog of PostgreSQL what is in the schema `crm_app`, and makes the endpoints. A change inside a
procedure needs only a migration. A new object or parameter also needs the catalog to be read again, which `./start.sh` does, and
`yarn api:gen` for the client.

[How it works](docs/how-it-works.md) follows one button from the SQL to the screen, and shows how to add your own.

## What you get

| You write | The front end gets |
|---|---|
| a view | a list with filters, sorting and pages, and one row by its `id` |
| a function with parameters | a report or a search |
| a procedure | an operation in one transaction |
| `raise exception … using errcode = 'U1001', column = 'price'` | status 400, with the text at the right field of the form |
| `@tool` in a comment | the operation is also a tool for an agent such as Claude Code, [on behalf of the person](docs/example.md#an-agent-on-behalf-of-a-person) |
| a policy on a table | each person sees only the rows meant for them, in every list and report |

The service itself has no right to any table. It can only use what is in the public schemas.

## The example

Ambit Studio has companies found by pre-sales, a CRM with offers sent as PDF by mail, delivery of projects, billing, requests for marketing, accounts and
a history of every change. The lists and numbers come from views and functions, and each change is made by a procedure. It has a light and
a dark theme. It is at an early stage.
[What is inside, and how the parts work together](docs/example.md).

<table>
  <tr>
    <td width="50%" valign="top"><img src="docs/screens/companies-list.png" alt="A table of companies with filters" /><br /><b>Companies.</b> The filters and the sorting come from the columns of a view.</td>
    <td width="50%" valign="top"><img src="docs/screens/leads-board.png" alt="A board with leads in three stages" /><br /><b>Leads.</b> A manager sees all of them, a sales person only their own.</td>
  </tr>
  <tr>
    <td width="50%" valign="top"><img src="docs/screens/sales-desk-calls.png" alt="Calls with one company, next to the tasks of today" /><br /><b>Sales desk.</b> One company, what was said, and the tasks of today.</td>
    <td width="50%" valign="top"><img src="docs/screens/invoice-settled.png" alt="An invoice with two lines and the VAT" /><br /><b>Invoice.</b> The number, the VAT and the total are made in the database.</td>
  </tr>
</table>

The companies and people are made up.

## Run it

Only Docker is needed.

```bash
git clone https://github.com/ambit-project/ambit.studio.app
cd ambit.studio.app
./start.sh --seed     # the whole system, with sample people, companies, leads and offers
```

| Address | What is there |
|---|---|
| <http://localhost:7510/quicklogin> | signs in as any of the sample people with one click |
| <http://localhost:7510> | the application. The administrator is `admin` with the password `app512` |
| <http://localhost:7510/scalar> | the API of all the services, made with [Scalar](https://github.com/scalar/scalar) |
| <http://localhost:7519> | the mail that was sent. It goes nowhere outside |

```bash
./start.sh            # without the sample data
./start.sh --stop     # stop, the data stays
./start.sh --help     # everything else
```

On Windows use `start.ps1` in PowerShell. It has the same options, written as `-Seed`, `-Stop` or `-Help`:

```powershell
powershell -ExecutionPolicy Bypass -File .\start.ps1 -Seed
```

Requests sent from the page of the API use your session, so sign in first as one of the sample people. The administrator has only accounts,
background tasks and the history of changes, and gets 403 from the CRM. The other [containers and their ports](docs/example.md#what-runs) are
in the description of the example.

Everybody has the same password, because this is a demonstration. To change it, or the ports, copy `infrastructure/.env.example` to
`infrastructure/.env`.

## Where C# is needed

| What | Why it is not in the database |
|---|---|
| signing in, passwords, cookies, limits of requests | this is HTTP and cryptography |
| pictures, logos, offers as PDF | a file is kept outside of the database |
| drawing a PDF, sending mail | it takes time and may fail, so a worker does it after the commit |
| copying data between services | work in the background, without a person |
| [`App.SqlContract`](src/Shared/App.SqlContract/README.md) | the library that makes the API |

How the API of the example is made:

| Part | Operations | C# |
|---|---|---|
| CRM with pre-sales, delivery and billing | **151, none written by hand** | 394 lines, 158 of them for logos and the PDF of offers |
| marketing and the history of changes, two small modules in the process of the gateway | 24, none written by hand | 48 lines |
| the worker, for the page of background tasks | 4, none written by hand | none for these operations |
| the gateway, for signing in, accounts, API keys and files of requests for marketing | 21, written by hand | all of them |
| the library `App.SqlContract` | makes the 179 above | about 2,500 lines, the same for every module |

The three services also share code for sessions, health checks and telemetry.

## Use it in your project

Copy the folder `src/Shared/App.SqlContract`. The gateway and the three services are a choice of this example: one ASP.NET Core application
is enough, and [One API](docs/one-api.md) builds it step by step.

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

## For SQL Server

The same idea for SQL Server 2022 and 2025 is in the repository [ambit-skills](https://github.com/ambit-project/ambit-skills), as
[a skill for Claude Code](https://github.com/ambit-project/ambit-skills/tree/main/skills/sqlserver-procedures-views) with
templates that also work without it: the library that makes the API in ASP.NET Core, a small area `shop` with its database, a service and tests.

It is a version of its own and not a switch in this library, and the CRM is only here. Some things differ. For example, a refusal has a number
but no field, and searching in a text needs a function with a parameter.

## When not to use it

- **The product has to run on several databases.** The rules are written for one. This repository is PostgreSQL, and for SQL Server there is
  [a separate version](#for-sql-server).
- **The team knows C# well, and SQL little.** Every rule is in PL/pgSQL, so everybody has to read and review it.
- **You want an API that differs from the database.** Here a column of a public view is a field of the API. When you rename it, the front end has
  to change too.
- **There is a lot of calculation and little data,** or an operation is mostly calls to other systems. This belongs in the application.
- **There will be no tests on a real database.** PostgreSQL finds a wrong name of a column in a procedure only when it runs.

[What it costs](docs/logic-in-postgresql.md#what-it-costs) says more, and [when to choose what](docs/logic-in-postgresql.md#when-to-choose-what)
compares it with an ORM.

## Documentation

| Document | What is in it |
|---|---|
| [How it works](docs/how-it-works.md) | one operation from the SQL to the screen, and how to add your own |
| [Logic in PostgreSQL](docs/logic-in-postgresql.md) | why the SQL is written like this, compared with EF Core and JPA, and [what it costs](docs/logic-in-postgresql.md#what-it-costs) |
| [Searching with row-level security](docs/search-with-rls.md) | why a search in a protected table is slow, four ways measured on a million rows, and which one won |
| [One API](docs/one-api.md) | the smallest application, in an empty folder |
| [Ambit Studio, the example](docs/example.md) | the parts of the system |
| [Database changes](db/database-changes.md) | what has changed in the database, the newest first, and which files came with each change |
| [App.SqlContract](src/Shared/App.SqlContract/README.md) | the rules of the library |

## Develop

Needs the .NET SDK from [`global.json`](global.json), and Docker for the tests, which start their own PostgreSQL, RustFS, RabbitMQ and Mailpit.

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

## License

[MIT](LICENSE)
