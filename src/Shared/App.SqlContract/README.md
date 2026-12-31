# App.SqlContract

Makes an HTTP API from a schema of PostgreSQL. It reads the catalog of the database at the start, so there are no endpoints, models or
queries to write in C#. It knows nothing about this system: another one can take the folder as it is.
[How it works](../../../docs/how-it-works.md) shows it on one real operation.

```csharp
builder.Services.AddSqlContract(options => options.Modules.Add(new("crm"))); // the schema crm_app

app.UseExceptionHandler();
app.MapSqlContract().RequireAuthorization("crm");
app.MapSqlContractReload("/internal/sql-contract/reload");  // keep it away from strangers
app.MapSqlContractDescription("/openapi/crm.json");
```

A host with its own way of asking for a reload calls `services.ReloadSqlContractAsync()` instead of mapping the address.

One host can have several modules. When each needs another permission, map them one by one. A module that is not mapped has no
addresses:

```csharp
app.MapSqlContract("marketing").RequireAuthorization("marketing");
app.MapSqlContract("audit").RequireAuthorization("audit");
app.MapSqlContractDescription("/openapi/audit.json", "audit");
```

| In the database | In the API |
|---|---|
| view `crm_app.companies` | `GET /api/crm/companies`, and `GET /api/crm/companies/{id}` when it has `id uuid` |
| function `crm_app.sales_by_month(p_year)` | `GET /api/crm/sales-by-month?year=2026` |
| procedure `crm_app.lead_win(p_id, inout p_row_version)` | `POST /api/crm/lead-win` with `id` and `rowVersion`, which comes back changed |

## Lists

- `taxId=`, `taxIdIn=a,b`, `createdAtFrom=` (this or later), `createdAtTo=` (before this), depending on the type of the column.
- `?q=` looks in the columns with `@search` in their comment, and `nameContains=` works for `@contains`. On a big table both need
  a trigram index: [Searching a list](../../../docs/logic-in-postgresql.md#searching-a-list).
- `sort`, `desc`, `pageSize`, and `page` or `after`. There is no count, only `hasMore`.
- An unknown parameter is refused, because a mistyped filter would quietly show everything.

## Descriptions, and tools for agents

The comment of a view, a function or a procedure is the description of its operation in OpenAPI. With `@tool` the operation also gets
`"x-tool": true`, which says that an agent may use it:

```sql
comment on view crm_app.leads_without_next_step is '@tool Open leads for which nobody has planned anything.';
```

- Nothing is a tool without the tag. An agent chooses worse from a long list, and not everything should be done by one.
- A tool without a sentence stops the start, because an agent chooses by it. PostgreSQL has no comments on parameters, so say here what
  their names do not.
- Of a view only the list is a tool. It finds one row with `id=`.
- The library only marks the operations. It does not run a server for agents.

## Refusals

A procedure refuses with a code, a text for the person and, when it concerns a field, a column:

```sql
raise exception 'A company with this tax number already exists.' using errcode = 'U1902', column = 'tax_id';
```

`U13xx` is 403, `U14xx` 404, `U19xx` 409 and any other `U1xxx` 400. The column comes to the form as `errors.taxId`. Names of
tables and constraints never leave the service.

## What it cares for

- Each request is one transaction. Procedures find the person in the setting `app.actor_id`, and reads cannot write.
- A connection is taken only for the time of the command, so a slow client does not hold it.
- A signed-in person is required, also at an unknown address.
- The start fails, with all the problems at once, when an object belongs to a role that skips row-level security, when the service has
  no right to it, or when it has a type or a name that cannot be used.

Everything in the schema is public to the front end. Keep helpers in another one.
