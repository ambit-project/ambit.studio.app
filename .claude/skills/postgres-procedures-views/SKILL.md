---
name: postgres-procedures-views
description: How to write tables, procedures, views and functions when the rules live in PostgreSQL and the HTTP API is made from its catalog. Use for every change in db/changelog, for a new operation, list, report or column, for row-level security, for an error code U1xxx, and when a field from the database has to reach the front end.
---

# Procedures and views in PostgreSQL

A write is a procedure, a read is a view or a function, and an HTTP API is made from the catalog of the database. The front end gets a
client generated from that API. There is no C# for an operation.

The examples are the code of [Ambit Studio](https://github.com/ambit-project/ambit.studio.app). Inside its repository, open the same path on the disk instead of the link. In another
project keep the rules, and use its own names of schemas and roles.

To see the whole way once, from an SQL file to a button, read [How it works](https://github.com/ambit-project/ambit.studio.app/blob/main/docs/how-it-works.md). To learn why the SQL is written like this, read
[Logic in PostgreSQL](https://github.com/ambit-project/ambit.studio.app/blob/main/docs/logic-in-postgresql.md).

Read more only when you need it:

| Before you | Read |
|---|---|
| add or change a table, a column, an index | [tables.md](references/tables.md) |
| write a procedure or a refusal | [procedures.md](references/procedures.md) |
| write a list, a search, a count, a report | [views-and-functions.md](references/views-and-functions.md) |
| touch permissions, policies, history, or another area | [roles-and-rows.md](references/roles-and-rows.md) |
| change what the front end gets, or the API does not load | [api-from-catalog.md](references/api-from-catalog.md) |
| add or delete a file in `db/changelog` | [liquibase.md](references/liquibase.md) |
| write a test | [testing.md](references/testing.md) |
| start a new area, or a new project | [templates](templates/README.md), a small area that works |

## Where things are

| Schema | What is in it | Who can use it |
|---|---|---|
| `crm`, `delivery`, `billing`, `marketing`, `auth`, `audit` | tables, triggers and helper functions | only the owner |
| `crm_app`, `presales_app`, `delivery_app`, `billing_app`, `marketing_app`, `audit_app` | views, functions and procedures. **Each of them is a public endpoint** | the service, without a grant |
| `…_internal`, `…_feed` | what one area gives another | what has its own `grant` |

| Role | What for |
|---|---|
| `app_owner` | owns everything, cannot sign in |
| `app_migrator` | runs Liquibase, acts as `app_owner`, makes and restores backups |
| `app` | the services. No right to any table |

Files are in `db/changelog/<area>/{tables,functions,procedures,triggers,views}/`, one object in a file, with the name
`<schema>.<object>.sql`. When a folder gets crowded, group them by subject, as in `procedures/leads/`.

## Rules

Those marked with a test fail in `Studio.Database.Tests` when broken. The others are up to you.

**Files**

1. **Never change a file in `tables/` that is already on the main branch.** It has run on other databases, and Liquibase refuses a
   changed one. Add a new file with a date, a number and a `--rollback`: [example](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/tables/20261230-04-add-client-consumers.sql).
2. **Everything else is `create or replace` in its own file with `runOnChange:true`.** Edit the file in place. Deleting the file does
   not delete the object, which needs a `drop` in a new file.
3. **Each file starts with `set local role app_owner;` and ends with `reset role;`.** Otherwise the object belongs to the migrations.
   *(test: `EverythingBelongsToTheOwner`)*
4. **Say why in `--comment:`, for those who read the file.** What the code does is visible in it.
5. **Say what it does in `comment on`, for those who use the API.** Each view, function and procedure in an `_app` schema has one, under
   its definition. It is the description in OpenAPI, so it is public.
   [How to write it](references/procedures.md#the-description). *(test: `EveryOperationSaysWhatItDoes`)*

**Writing**

6. **Services write only through a procedure in `<area>_app`,** named `<thing>_<verb>`: `lead_win`, not `lead_save` with flags. The name
   is also the address.
7. **`security definer` and `set search_path = pg_catalog, pg_temp`,** and every name with its schema. Without the path, somebody could
   put their own object in front of yours. *(test: `RoutinesOfServicesRunAsTheOwnerWithAFixedPath`)*
8. **The permission comes first:** `auth_internal.require_permission('leads.manage')`. It returns the person. Never take the person from
   a parameter, because the browser sends parameters. *(test: `WithoutThePermissionNothingIsWritten` in each service calls every
   procedure and counts them, so change the number)*
9. **Lock the row and compare its version** before a change, with a helper such as [`crm.lead_lock`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/functions/leads/crm.lead_lock.sql). The version is `xmin`, comes in
   as `inout p_row_version` and goes back with the new value. When two rows are locked, always in the same order.
10. **No `commit`, no `rollback`, no `exception` block.** One request is one transaction, and the service ends it. A caught error would
    hide a half-done operation.
11. **No SQL put together from texts.** *(test: `NoRoutineRunsSqlMadeOfTexts`)*

**Refusing**

12. **`raise exception '<text for the person>' using errcode = 'U1…', column = '<field>'`.** The text is shown as it is, so write what
    to do. `column` is the parameter without `p_`, and marks the field in the form. Leave it out when no single field is wrong.

    | Code | HTTP | When |
    |---|---|---|
    | `U10xx` | 400 | a value is wrong |
    | `U13xx` | 403 | the person may not do this |
    | `U14xx` | 404 | does not exist, or is not visible. Never say which |
    | `U19xx` | 409 | the state does not allow it. `U1901` is an old version, `U1902` a value that is taken |

    Look for an existing code with `grep -rhoE "errcode = 'U[0-9]+'" db/changelog | sort -u`. The same rule has the same code
    everywhere.
13. **The table defends itself too,** with `not null`, `check`, `unique`, foreign keys and `exclude`. The procedure gives the good text,
    the constraint catches what the procedure forgot and what two people do at once.

**Reading**

14. **A list is a view. A question that needs a parameter is a function** with `returns table (…)` and `stable`. A `GET` runs in a
    read-only transaction, so a function that writes fails.
15. **Raw values.** No formatting, no `select *`. When a list shows the name of another thing, give both: `company_id` and
    `company_name`. A row that can be edited has `id` and `row_version`.
16. **Filters, sorting and pages of a view come by themselves.** Do not write them. `comment on column … is '@search'` adds a column to
    `?q=`.

    **Start the description with `@tool` only when an agent should use the operation.** Never mark a change of accounts, invoices or
    payments, sending to a client, or deleting.

**Who sees what**

17. **Which rows a person sees is a policy on the table,** never a `where` in each view. Use `enable` and also `force row level
    security`, because views and procedures run as the owner. Put the functions of a policy in `(select …)`, so they run once for a
    query. [Example](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/tables/20261230-02-create-leads.sql).
18. **On such a table do not use `insert … returning`.** It also asks whether the new row is visible. Take the id from `uuidv7()` first,
    as [`lead_create`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/procedures/leads/crm_app.lead_create.sql) does.
19. **An area uses only its own tables.** From others it gets what they put in `…_internal` or `…_feed`. *(test:
    `AnAreaUsesOnlyItsOwnTables`)*
20. **Each table whose rows people update has a trigger with `audit.log_change`.** A table where rows were only added and deleted may
    be without one, so its first `update` comes together with the trigger. Its arguments are the columns to leave out: ids,
    `created_at`, secrets. A new column gets a history by itself, so add it to `db/followed-columns.json`, or leave it out in the
    trigger. *(test: `OnlyTheseColumnsHaveAHistory`, which does not notice a missing trigger)*

## Changing what the front end already uses

| Change | What to do |
|---|---|
| the body of a procedure or a function | edit the file |
| a new column of a view | add it **at the end** of the list. In the middle, PostgreSQL refuses |
| a column renamed, removed or with another type | `drop view if exists` above the new version, and change the front end |
| any change of parameters | `drop procedure if exists <name>(<old types>);` above the new version. Otherwise there are two, and the API does not load |

## Order of work

1. Look for what is already there: `ls db/changelog/<area>/*`, and the procedure most like yours. Copy its shape.
2. Table or column, in a new dated file. Constraints, indexes for the queries you are going to write, the policy, the trigger.
3. Helper functions, then the procedure, then the view or the function.
4. A test in `src/App.<Area>/Studio.<Area>.Tests`, on a real PostgreSQL and with the role `app`: it works, each refusal with its code
   and column, an old version, and somebody else's row. Pattern: [`LeadStagesTests`](https://github.com/ambit-project/ambit.studio.app/blob/main/src/App.Crm/Studio.Crm.Tests/Leads/LeadStagesTests.cs).
5. Run the tests. The first run with `UPDATE_API=1` writes the new description of the API, so look at its diff: it is what becomes
   public.

   ```bash
   UPDATE_API=1 dotnet test --project src/App.Crm/Studio.Crm.Tests
   dotnet test --project src/Database/Studio.Database.Tests
   ```
6. Generate the client and use it:

   ```bash
   cd web && yarn api:gen && yarn check
   ```
7. `./start.sh` runs the migrations and loads the API again in a running system.

## Before you finish

- [ ] No file in `tables/` that was already on the main branch is different.
- [ ] Nothing in an `_app` schema that should not be public. A helper goes to the schema with the tables.
- [ ] Each new or changed object in an `_app` schema has a `comment on` that is true.
- [ ] The procedure asks for a permission, locks, checks the version, and refuses with a code from the right group.
- [ ] The front end gets a new column at the end, and nothing it uses has disappeared.
- [ ] Every table that a procedure updates has a trigger of history, and `db/followed-columns.json` knows the new columns.
- [ ] `db/database-changes.md` has an entry at the top about the change, with its files.
- [ ] There is a test for each refusal, not only for success.
- [ ] `web/openapi/*.json` and `web/src/api/generated` are written again and committed.
- [ ] No endpoint, model or query written by hand in C#.
