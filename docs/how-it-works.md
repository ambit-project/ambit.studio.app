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
- [Add an operation yourself](#add-an-operation-yourself)
- [Changing what exists](#changing-what-exists)
- [What is still C#](#what-is-still-c)
- [What it costs](#what-it-costs)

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

- a view or a procedure belongs to a role that skips row-level security. These are the rules of a table that say who sees which row, and
  without them everybody would see everything,
- two procedures have the same name and different parameters,
- a function may change data, because reading must not,
- a parameter has a type that the library does not know.

It does not stop at the first problem. It lists all of them, so you repair them in one go.

When the database is not there yet, the service waits for it and answers `503` in the meantime.

**After a change in SQL** it depends on what was changed:

- The body of a procedure: run the migration, and the next request uses the new code.
- A new procedure, a new parameter, a new column: the service also has to read the catalog again. It can do this without a restart, and
  `./start.sh` asks for it after each migration. When the new catalog has a problem, the service keeps working with the previous one.

### After a migration on a server

A pipeline asks for the same from outside. An administrator makes a key on the page **API keys**, and the pipeline keeps it as a secret:

```bash
curl --fail-with-body -X POST -H "X-Admin: $STUDIO_API_KEY" https://studio.example/api/admin/contract-reload
```

The gateway reads the catalog again and tells all services to do so. The answer has a line for each of them:

```json
[
  { "name": "gateway", "succeeded": true, "objects": 15, "fingerprint": "3b1f0c9a7d52e864", "error": null },
  { "name": "crm", "succeeded": false, "objects": null, "fingerprint": null, "error": "The SQL contract is not valid: …" }
]
```

- **`200` means that all have the new contract,** and `502` that at least one has not. The others are loaded anyway, and the one that failed keeps
  the previous contract. `curl` then ends with an error, and so does the step of the pipeline.
- **The key can do only this.** It is shown once, and the database knows only [its hash](../db/changelog/auth/tables/20261231-04-create-api-keys.sql).
  It ends after 30, 90 or 365 days, or when it is revoked. While the person who made it is blocked or not an administrator, it does not work.
  When that person comes back, so does the key. Revoke it if somebody else could have seen it.
- **Behind another proxy, tell the gateway about it.** Put its network into `TRUSTED_PROXIES`, e.g. `10.0.0.0/24`. After 20 wrong keys an address
  waits up to 15 minutes, and without this setting everybody has the address of the proxy.
- **Only one copy is reached.** With many copies of the gateway or of a service, the others keep the previous contract until they start again.
  Restart them instead.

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

**Two people at the same moment** get the same result. `open_lead_lock` also locks the row until the end of the transaction, so the second
call waits. When the first one commits, the version is new, and the second person gets this `409`. The lead is won once.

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

In the answer the column has the name that the form knows. It is the parameter without `p_`, changed in the same way as `rowVersion` above:

```json
"errors": { "happenedAt": ["Enter a time from the last 7 days."] }
```

[`placeErrors.ts`](../web/src/api/placeErrors.ts) gives the text to the field "When", and what fits no
field goes above the form. The rule and its text are in one place, and the form has no copy of them.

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

Filters come from the columns. `@search` in the comment says that `?q=` looks into the name of the company.
[Searching a list](logic-in-postgresql.md#searching-a-list) shows this from the index to the address. A misspelled filter, like
`?stge=offer`, is refused with `400`. Otherwise the person would get all leads and think that they were filtered.

The view can also say in a sentence what it is. The sentence goes to the description of the API, and `@tool` marks what an agent may use:

```sql
comment on view crm_app.leads_without_next_step is '@tool Open leads that the person may see and for which nobody has planned anything.';
```

After the next reload the service for agents has it as a tool. [How an agent gets in](example.md#an-agent-on-behalf-of-a-person).

**A function is for a question with a parameter.** The sales report needs a year before it can count anything:

Source: [`crm_app.sales_by_month.sql`](../db/changelog/crm/functions/reports/crm_app.sales_by_month.sql)

```sql
create or replace function crm_app.sales_by_month(p_year integer, p_currency text default 'PLN')
    returns table (
```

This is `GET /api/crm/sales-by-month?year=2026`. A parameter with a default can be left out.

**Who sees what.** Neither the view nor the function says that a sales person sees only their own leads. The table says it, in a policy. This is
row-level security:

Source: [`20261230-02-create-leads.sql`](../db/changelog/crm/tables/20261230-02-create-leads.sql)

```sql
create policy leads_visible on crm.leads
```

PostgreSQL adds it to every query of this table. Anna asks for the list and for the report and gets her leads. Her manager asks the same
addresses and gets the leads of everybody. The person is the one set at the start of the transaction, and without a person there are no
leads at all.

It works in procedures too. PostgreSQL normally lets the owner of a table skip its policies, and the procedures run as the owner, so the
tables with policies have `force row level security`. For Anna, the lead of somebody else does not exist, so she cannot win it either.

## Add an operation yourself

A new button on the page of a lead: **Call tomorrow**. It plans a call for the next day at nine. This operation is not in the repository.
Do it in a fresh clone, because at the end all of it is removed, together with the data.

You need Docker, the .NET SDK from [`global.json`](../global.json) and Node.js 24 or newer.

**1. Write the procedure** in a new file, `db/changelog/crm/procedures/leads/crm_app.lead_call_tomorrow.sql`:

```sql
--liquibase formatted sql

--changeset studio:procedure-crm-app-lead-call-tomorrow runOnChange:true splitStatements:false stripComments:false
--comment: Plans a call about a lead for tomorrow at nine.
set local role app_owner;

create or replace procedure crm_app.lead_call_tomorrow(p_id uuid, out p_activity_id uuid)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_lead crm.leads;
    v_tomorrow date := (now() at time zone 'Europe/Warsaw')::date + 1;
begin
    perform auth_internal.require_permission('leads.manage');
    select l.* into v_lead from crm.leads as l where l.id = p_id;
    if not found then
        raise exception 'This lead does not exist.' using errcode = 'U1402';
    end if;
    if v_lead.closed_at is not null then
        raise exception 'This lead is closed. Open it again to plan a call.' using errcode = 'U1911';
    end if;
    call crm_app.activity_create(
        p_kind => 'call',
        p_title => left('Call about: ' || v_lead.title, 200),
        p_starts_at => (v_tomorrow + time '09:00') at time zone 'Europe/Warsaw',
        p_id => p_activity_id,
        p_lead_id => p_id);
end
$$;
comment on procedure crm_app.lead_call_tomorrow is 'Plans a call about an open lead for tomorrow at 9:00 in Poland, for the person who
    sends it.';

reset role;
```

What is around the procedure:

- Liquibase runs every `.sql` file of this folder, so there is no list to add it to.
- The first line is the same in each file. `studio:procedure-…` is the name of this change, and it must be different from all the others.
- `runOnChange` means: run the file again whenever it changes.
- `set local role app_owner` makes the procedure belong to the owner of the tables, and `security definer` lets it work with the rights of
  that owner. The service itself has no rights to the tables.
- `comment on` says in the description of the API what the operation does. Without it a test fails.

The two refusals use codes from the table [above](#when-the-database-says-no). The procedure calls another one, `activity_create`, so the
rules of a planned call are not repeated.

**2. Start the system.** This runs the migration and adds sample data:

```bash
./start.sh --seed
```

**3. Call it.** There is no button yet, but the address is already there. Sign in as Anna, take one of her leads, and plan the call:

```bash
api=http://localhost:7510/api
send() { curl -s -b cookies.txt -c cookies.txt -H 'Origin: http://localhost:7510' -H 'Content-Type: application/json' "$@"; }
send $api/auth/sign-in -d '{"login":"anna.nowak","password":"app512"}'
id=$(send "$api/crm/leads?stage=new&pageSize=1" | grep -o '"id":"[^"]*"' | cut -d'"' -f4)
send $api/crm/lead-call-tomorrow -d "{\"id\":\"$id\"}"
```

The answer is `{"activityId":"…"}`. With the id of a lead that is already won, it is `409` and
"This lead is closed. Open it again to plan a call."

**4. Run the tests of the CRM.**

```bash
dotnet run --project src/App.Crm/Studio.Crm.Tests
```

They start their own database, so the running system is not touched. Two of them fail, and both are meant to:

- `TheDescriptionOfTheCrmIsUpToDate`: the API is different from its copy in the repository. Step 5 writes it again.
- `WithoutThePermissionNothingIsWritten`: it calls every procedure as somebody who has no permission, and expects 21 of them. Now there are
  22. Nothing is wrong with yours, but somebody has to confirm that it belongs here. Change the number in
  [`PermissionsTests.cs`](../src/App.Crm/Studio.Crm.Tests/PermissionsTests.cs).

**5. Generate the client.** With `UPDATE_API=1` the same tests write the description to `web/openapi/crm.json`. This time all of them pass:

```bash
UPDATE_API=1 dotnet run --project src/App.Crm/Studio.Crm.Tests
cd web
corepack yarn install
corepack yarn api:gen
```

**6. Add the button.** In [`leadQueries.ts`](../web/src/features/leads/leadQueries.ts) import `crmLeadCallTomorrow` next to the others, and
add:

```ts
export function useCallTomorrow() {
	return useMutation({
		mutationFn: (id: string) => crmLeadCallTomorrow({ id }),
		onSettled: useRefresh(),
	});
}
```

In [`LeadPage.tsx`](../web/src/features/leads/LeadPage.tsx) import `useCallTomorrow`. In `Actions` call it next to `useCan`, and put the
button before `ChangeLeadDialog`:

```tsx
const callTomorrow = useCallTomorrow();
…
<Button variant="outline" onClick={() => callTomorrow.mutate(lead.id)}>
	Call tomorrow
</Button>
```

**7. Look at it.**

```bash
corepack yarn check
cd ..
./start.sh
```

Open <http://localhost:7510/quicklogin>, choose Anna, then one of her leads. After a click the call is on the list of tasks.

You wrote one SQL file, one number in a test and a few lines of TypeScript. Nothing in the services. An operation that stays would also need
its own test and would show a refusal on the page, as the other buttons there do.

**8. Remove it.** The second line deletes the database with **all** data:

```bash
git restore . && git clean -fd db web/src && rm cookies.txt
./start.sh --clean
```

Deleting the file alone would not be enough. The procedure would stay in the database, and so would its address.

## Changing what exists

The names in SQL are the API, so some changes are safe and some break the front end.

| Change | What happens |
|---|---|
| the body of a procedure | works from the next request |
| a new column at the end of a view | safe; the list also gets a new filter |
| a new parameter with a default, at the end | the front end keeps working, but the old version has to be dropped, see below |
| a parameter without a default, renamed or removed | the old version has to be dropped, and the front end has to change too |
| a new column in the middle of a view | PostgreSQL refuses: `create or replace` can only add at the end |
| a column of a view with another name or type, or a removed one | PostgreSQL refuses, and the view has to be dropped first; the front end has to change too |

New parameters surprise people. For PostgreSQL a procedure with other parameters is another procedure, so after `create or replace` there
are two. The service does not guess which one you mean. When it reads the catalog again, it answers:

```
The SQL contract is not valid:
crm_app.lead_call_tomorrow: there are more objects with this name. Drop the old signature.
```

It keeps working with the previous API. The repair is one line above the new version, with the old parameters. This is a real one:

Source: [`crm_app.leads_count.sql`](../db/changelog/crm/functions/leads/crm_app.leads_count.sql)

```sql
drop function if exists crm_app.leads_count(text, uuid, text);
```

So after a change of parameters or columns the order is: the SQL file, with a `drop` where the table asks for one, `./start.sh`, the tests
with `UPDATE_API=1`, `yarn api:gen`, `yarn check`. After a change of the body, `./start.sh` is enough.

A table is different. Its file has already run, on other computers too, so nobody changes it. A new column goes to a new file with
`alter table`.

## What is still C#

Not everything belongs in the database. This is written by hand:

- **Signing in**, in the [gateway](../src/App.Gateway/Studio.Gateway): passwords, the cookie, limits of attempts and of requests.
- **Files**: a photo or a logo is checked and put in a storage of files, not in PostgreSQL. An offer is drawn as PDF, and
  sent by mail, by the [worker](../src/App.Jobs/Studio.Jobs.Worker/Offers). A procedure only
  [orders it](example.md#work-in-the-background), in the same transaction as the rest.
- **Copies between services**: billing needs the names of clients from the CRM. A
  [loop in the background](../src/App.Billing/Studio.Billing.Api/Copies/ClientFeed.cs) takes the changes from one part and gives them to another.

The rule: what needs only the data of this system is SQL. What touches the network, files or secrets is C#.

## What it costs

- **Mistakes are found late.** PostgreSQL checks the syntax of a PL/pgSQL procedure when it is created, but not the names of tables and
  columns. A typo appears when the line runs, so every procedure needs a test, and the test needs a real database.
- **The API depends on the names in SQL.** There is no layer between them where a name could be kept the same.
- **One mistake at a time.** The first `raise exception` ends the call, so a long form is corrected in steps.
- **The library is yours to keep.** `App.SqlContract` is about 2,500 lines of C#. When it lacks a type, somebody has to add it.
- **It stays with PostgreSQL.** The rules use its features. Another database means writing them again.

Do not choose this when the product has to run on several databases, when most of the work is calling other systems, or when the team does
not want to write SQL. The longer list, and a comparison with an ORM, is in
[Logic in PostgreSQL](logic-in-postgresql.md#what-it-costs).
