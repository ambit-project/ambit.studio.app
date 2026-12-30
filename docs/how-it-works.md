# How it works

In Ambit Studio you write a procedure or a view in PostgreSQL, and the endpoint, the OpenAPI description and the TypeScript client are made
from it. This page follows one real operation all the way: a sales person opens a lead and presses **Won**.

The code is from this repository, with a link to each file. A line with `…` means that something was left out.

- [In one picture](#in-one-picture)
- [One operation, four files](#one-operation-four-files)
- [When the service starts](#when-the-service-starts)
- [When a request comes](#when-a-request-comes)
- [When the database says no](#when-the-database-says-no)
- [Reading](#reading)

This page is about the way from SQL to the button. How the SQL itself is written, with locks, policies and history, is in
[Logic in PostgreSQL](logic-in-postgresql.md).

## In one picture

```mermaid
flowchart LR
  F[SQL file] -->|Liquibase| C[(PostgreSQL<br/>catalog)]
  C -->|read at start| S[Service]
  S --> E[Endpoint]
  S --> O[OpenAPI<br/>document]
  O -->|orval| T[TypeScript<br/>client]
  T --> B[Button]
  B -.->|calls| E
```

PostgreSQL keeps a list of everything that is in it: each view with its columns, each procedure with its parameters and their types. This
list is called the catalog. The service reads it and has all it needs to know what the API looks like.

So nobody writes a controller, a request class or a mapping for the lead. The price is that the names in SQL are the names in the API.
When you rename a column, you change the API.

## One operation, four files

**1. The procedure. A person writes it.** It says who may win a lead, what changes, and what comes back.

Source: [`crm_app.lead_win.sql`](../db/changelog/crm/procedures/leads/crm_app.lead_win.sql)

```sql
create or replace procedure crm_app.lead_win(p_id uuid, inout p_row_version bigint)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_lead crm.leads;
begin
    perform auth_internal.require_permission('leads.manage');
    v_lead := crm.open_lead_lock(p_id, p_row_version);
    p_row_version := crm.lead_move(v_lead, 'won');
    …
end
$$;
```

The left out part makes the company a client when this is its first sale. `p_row_version` is the version of the lead that the person saw.
It is `inout`, so it goes in with the request and comes back with the new value.

**2. The description of the API. Generated.** The service writes it from the catalog, and a test keeps a copy in the repository.

Source: [`crm.json`](../web/openapi/crm.json)

```json
"/api/crm/lead-win": {
  "post": {
    "operationId": "crm_lead_win",
    …
    "summary": "Procedure crm_app.lead_win",
```

**3. The client. Generated.** [orval](https://orval.dev) makes it from the description.

Source: [`endpoints.ts`](../web/src/api/generated/crm/endpoints.ts)

```ts
export const crmLeadWin = async (crmLeadWinRequest: CrmLeadWinRequest, options?: Parameters<typeof request>[1]): Promise<CrmLeadWinResult> => {
```

**4. The call. A person writes it.** The button takes the lead from the screen and sends its id and version.

Source: [`leadQueries.ts`](../web/src/features/leads/leadQueries.ts)

```ts
case "won":
	return crmLeadWin({ id, rowVersion });
```

The names follow simple rules:

| In SQL | In the API | In TypeScript |
|---|---|---|
| schema `crm_app` | `/api/crm/` | `crm…` |
| procedure `lead_win` | `POST /api/crm/lead-win` | `crmLeadWin` |
| parameter `p_row_version` | field `rowVersion` | `rowVersion` |

Only what is in a schema with `_app` at the end gets an address. `crm.lead_move`, used above, is in `crm`, so nobody can call it from
outside.

If somebody changes a parameter of the procedure and generates the client again, the TypeScript compiler shows each place that no longer
fits. If they forget to generate it, the test of the description fails.

## When the service starts

The CRM service has no list of its endpoints. This is all its own code says about them:

Source: [`CrmApp.cs`](../src/App.Crm/Studio.Crm.Api/CrmApp.cs)

```csharp
app.MapServiceApi("crm", permission: "crm.view");
```

At the start, before the first request:

1. It asks the catalog for the views, functions and procedures of `crm_app`, with their columns, parameters and types.
2. It checks whether an API can be made from them.
3. It builds the addresses and the OpenAPI document.

The work is done by [`App.SqlContract`](../src/Shared/App.SqlContract/README.md), a library in this repository. It knows nothing about leads
or invoices.

The check in step 2 matters, because a mistake there would be a hole or a strange error later. The service refuses to start, among others,
when:

- a view or a procedure belongs to a role that skips row-level security, because then everybody would see everything,
- two procedures have the same name and different parameters,
- a function may change data, because reading must not,
- a parameter has a type that the library does not know.

It does not stop at the first problem. It lists all of them, so you repair them in one go.

When the database is not there yet, the service waits for it and answers `503` in the meantime.

**After a change in SQL** it depends on what was changed:

- The body of a procedure: run the migration, and the next request uses the new code.
- A new procedure, a new parameter, a new column: the service also has to read the catalog again. It can do this without a restart, and
  `./start.sh` asks for it after each migration. When the new catalog has a problem, the service keeps working with the previous one.

## When a request comes

```mermaid
sequenceDiagram
  participant B as Browser
  participant G as Gateway
  participant S as CRM service
  participant D as PostgreSQL
  B->>G: POST /api/crm/lead-win, cookie
  G->>S: the same, hash of the session token
  S->>D: whose session is it?
  D-->>S: Anna, with her permissions
  S->>D: begin
  S->>D: set_config: the person is Anna
  S->>D: call crm_app.lead_win(…)
  D-->>S: the new version
  S->>D: commit
  S-->>B: 200 { "rowVersion": … }
```

**Who is asking.** The browser has a cookie with a random token. The database keeps only its hash. The gateway passes the hash on, and the
service asks the database by itself whose session it is. It does not take the word of the gateway for who the person is.

**May this person be here at all.** The permission `crm.view`, given in `MapServiceApi` above, is checked by the service, before anything is
called. Whether the person may win a lead is checked by the procedure, in its first line.

**One request is one transaction.** Before the call, the service tells the database who is asking and whether anything may be changed:

Source: [`ContractRunner.cs`](../src/Shared/App.SqlContract/Endpoints/ContractRunner.cs)

```csharp
"select set_config('transaction_read_only', $1, true), set_config($2, $3, true)",
```

The `true` at the end means "only in this transaction". The next request, on the same connection, starts with nothing. For `lead_win` the
transaction may write. For every `GET` it is read-only, so a function that tried to change something would fail.

**The call.** The service puts the values from the request into parameters, by name, and runs:

```sql
call crm_app.lead_win(p_id => $1, p_row_version => $2)
```

The values are never part of the text of the SQL. A field that the procedure does not have is refused.

**The end.** When the procedure finishes, the service commits. When anything fails, all of it is rolled back: the stage, the history and
the new client. The answer is sent after the commit, so "saved" means saved.

> **What this does not protect against:** the service itself sets who is asking. A service that somebody took over could act as another
> person. It still has no rights to the tables, only to what the database gave it.

## When the database says no

Anna opened the lead in the morning. In the meantime her manager changed it. Anna presses **Won**, and `crm.open_lead_lock` sees that the
version is no longer the same:

Source: [`crm.lead_lock.sql`](../db/changelog/crm/functions/leads/crm.lead_lock.sql)

```sql
raise exception 'Someone changed this lead in the meantime. Reload it and try again.' using errcode = 'U1901';
```

The transaction ends and nothing is saved. This is what the browser gets, with status `409`:

```json
{
  "title": "Conflict",
  "status": 409,
  "detail": "Someone changed this lead in the meantime. Reload it and try again.",
  "dbError": "U1901",
  …
}
```

The text in SQL is the text on the screen. The code decides about the status:

| Code | Status | Meaning |
|---|---|---|
| `U13…` | 403 | not allowed |
| `U14…` | 404 | does not exist, or this person may not see it |
| `U19…` | 409 | somebody was faster, or the state does not allow it |
| other `U1…` | 400 | something in the request is wrong |

**A wrong field.** A person writes down a call and gives a date from years ago. This time the procedure also names the column:

Source: [`crm_app.action_log.sql`](../db/changelog/crm/procedures/actions/crm_app.action_log.sql)

```sql
raise exception 'Enter a time from the last 7 days.' using errcode = 'U1036', column = 'happened_at';
```

In the answer the column has the name that the form knows:

```json
"errors": { "happenedAt": ["Enter a time from the last 7 days."] }
```

The form puts the text under the field "When". The rule and its text are in one place, and the form has no copy of them.

**What nobody planned.** When a rule of a table stops something that the procedure let through, the person gets a general text. The name
of the table and of the rule goes only to the log of the service.

The drawback: `raise exception` stops at the first mistake. A form with three wrong fields shows them one after another.

## Reading

A procedure changes something. For reading there are views and functions.

**A view is a list.** `crm_app.leads` joins leads with companies and people:

Source: [`crm_app.leads.sql`](../db/changelog/crm/views/leads/crm_app.leads.sql)

```sql
create or replace view crm_app.leads as
select l.id, l.title, l.company_id, c.name as company_name, l.owner_id, p.name as owner_name, l.stage,
…
from crm.leads as l
join crm.companies as c on c.id = l.company_id
left join auth_internal.people as p on p.id = l.owner_id;
comment on column crm_app.leads.company_name is '@search';
```

This gives two addresses. `GET /api/crm/leads/{id}` is one lead, and `GET /api/crm/leads` is a list with filters, sorting and pages:

```
GET /api/crm/leads?stage=offer&sort=nextStepAt&pageSize=1
```

Filters come from the columns. `@search` in the comment says that `?q=` looks into the name of the company. A misspelled filter, like
`?stge=offer`, is refused with `400`. Otherwise the person would get all leads and think that they were filtered.

**A function is for a question with a parameter.** The sales report needs a year before it can count anything:

Source: [`crm_app.sales_by_month.sql`](../db/changelog/crm/functions/reports/crm_app.sales_by_month.sql)

```sql
create or replace function crm_app.sales_by_month(p_year integer, p_currency text default 'PLN')
    returns table (
```

This is `GET /api/crm/sales-by-month?year=2026`. A parameter with a default can be left out.

**Who sees what.** Neither the view nor the function says that a sales person sees only their own leads. The table says it, in a policy:

Source: [`20261230-02-create-leads.sql`](../db/changelog/crm/tables/20261230-02-create-leads.sql)

```sql
create policy leads_visible on crm.leads
```

PostgreSQL adds it to every query of this table. Anna asks for the list and for the report and gets her leads. Her manager asks the same
addresses and gets the leads of everybody. The person is the one set at the start of the transaction, and without a person there are no
leads at all.
