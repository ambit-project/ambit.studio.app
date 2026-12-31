# The API from the catalog

The library is [`App.SqlContract`](https://github.com/ambit-project/ambit.studio.app/blob/main/src/Shared/App.SqlContract/README.md). It reads the schema at the start of the service. It knows nothing about
this system, so another project can copy the folder.

| In SQL | In the API | In the client |
|---|---|---|
| view `crm_app.leads` | `GET /api/crm/leads`, and `/{id}` when it has `id uuid` | `crmLeadsList`, `crmLeadsGet` |
| function `crm_app.sales_by_month(p_year)` | `GET /api/crm/sales-by-month?year=2026` | `crmSalesByMonth` |
| procedure `crm_app.lead_win(p_id, inout p_row_version)` | `POST /api/crm/lead-win` with `id`, `rowVersion` | `crmLeadWin` |

- The text of `comment on` is the `description` of the operation. `@tool` in it becomes `x-tool`.
- `inout` and `out` parameters come back. Without them the answer is `204`.
- A view and a function always give `{ "items": [ … ] }`. A list also has `hasMore` and `next`. There is no total.
- A column of a view may be null in the client, unless it comes straight from a `not null` column. The columns of a function may always be
  null.
- An unknown field or filter is refused, because a misspelled one would quietly do nothing.

## When it does not load

It lists all the problems at once:

| Text | Repair |
|---|---|
| there are more objects with this name | `drop` the old parameters above the new version |
| has to start with p_ | rename the parameter |
| a function only reads, so it has to be stable | add `stable`, or make it a procedure |
| a function has to return a table | a helper goes to the schema with the tables |
| has the type …, which is not supported | known ones: `uuid`, `text`, `varchar`, `date`, `timestamptz`, `numeric`, whole numbers, `boolean`, `jsonb`, `bytea`, and arrays |
| two filters would have the name | rename a column, for example `page` or `sort` |
| this service has no right to use it | it was made without `set local role app_owner` |

A running service keeps the previous API. One that is just starting stops.

## After a change

1. The body of a procedure: only the migration.
2. Anything else in an `_app` schema, also only a comment: the service reads the catalog again. `./start.sh` does it.
3. The description, which is in the repository, so a review shows what became public:

   ```bash
   UPDATE_API=1 dotnet test --project src/App.Crm/Studio.Crm.Tests
   git diff web/openapi
   cd web && yarn api:gen && yarn check
   ```

Without step 3 the test `TheDescriptionOfTheCrmIsUpToDate` fails. Never edit `web/openapi` or `web/src/api/generated` by hand.

## In the front end

- Use the generated function in a query or a mutation next to the others of its area, as in
  [`leadQueries.ts`](https://github.com/ambit-project/ambit.studio.app/blob/main/web/src/features/leads/leadQueries.ts).
- After a write, refresh what it could change, also in other areas: a won lead makes a client.
- `errors` in a refusal goes to the field, the rest above the form: [`placeErrors.ts`](https://github.com/ambit-project/ambit.studio.app/blob/main/web/src/api/placeErrors.ts).
- `dbError` is the code. Compare it only when the page has to do something special, as with `U1901`.

## What is not made here

Signing in, files and copies between services are written by hand in C#, with Dapper calling routines from `…_internal` and `…_feed`. When
you are about to write an endpoint for a
company or a lead, stop: a procedure is missing.
