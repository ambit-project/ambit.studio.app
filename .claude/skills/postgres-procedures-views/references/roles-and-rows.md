# Roles, rows and history

## Who may use what

A grant is needed only outside the public schemas:

| Where | What happens with a new object |
|---|---|
| `crm_app`, `presales_app`, `delivery_app`, `billing_app`, `marketing_app`, `audit_app` | open to the service at once, so it is an endpoint |
| `…_internal`, `…_feed` | closed. Its own file ends with `grant execute on function … to app;`, and it goes to the list in `OnlyTheseHelpersAreOpen` |
| schemas with tables | closed, and stays so |

This comes from [default privileges](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/schemas/20261230-03-grant-schemas.sql). They work only for what `app_owner` creates, which is one more reason
for `set local role app_owner`.

The owner has no `bypassrls` and is not a superuser. With either of them, every view would show everything, so the API refuses to load.

## The person

The service sets `app.actor_id` in each transaction. In SQL:

| Ask | With |
|---|---|
| who is it | `auth_internal.actor_id()`, null when nobody |
| may they do this, or refuse | `auth_internal.require_permission('leads.manage')`, returns the person |
| may they do this, yes or no | `auth_internal.has_permission('leads.all')` |

A permission is a row in `auth.role_permissions`. A new one is added with an `insert` in a new file:
[add-accountant](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/auth/tables/20261230-03-add-accountant.sql). Ask for a permission, never for a role.

## Rows

```sql
alter table crm.leads enable row level security;
alter table crm.leads force row level security;
create policy leads_visible on crm.leads
    using (owner_id = (select auth_internal.actor_id()) or (select auth_internal.has_permission('leads.all')))
    with check (true);
```

- `force`: the owner of a table skips its policies, and all views and procedures run as the owner.
- `(select …)`: the function runs once for the query, and not once for each row.
- `with check (true)`: which change is allowed is decided by the procedures, with a text that a person understands.
- A table that belongs to another one asks about it, and the policy of that one works too:
  `using (exists (select from crm.leads as l where l.id = lead_id))`.

**What follows from it:**

- A procedure does not find the row of somebody else. It answers "does not exist", and this is right.
- `insert … returning` fails when the new row is not visible. Take the id first.
- A unique index sees all rows, also hidden ones. Think whether the refusal gives away something secret.

Which tables have a policy? Only those where people see different rows. Companies have none: everybody in sales sees all of them, and so
they can be searched with an index.

A table with a policy cannot use a trigram index for `ilike`. While it is small, that is fine. When it is large, put the searched text in a
table without a policy that `app` cannot read, and join it in the view:
[`crm.lead_search`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/tables/20261231-04-add-lead-search.sql), with [the numbers and the traps](https://github.com/ambit-project/ambit.studio.app/blob/main/docs/search-with-rls.md).
Never mark `ilike` as `leakproof`. A migration that reads a table with `force` as its owner gets no rows, and no error.

## The history of changes

```sql
create or replace trigger leads_log
    after insert or update or delete on crm.leads
    for each row execute function audit.log_change('id', 'created_at');
```

The first argument is the column with the id. The others have **no** history: secrets, `created_at`, counters.

- A file for each table in `triggers/`. The list of followed columns is in [`followed-columns.json`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/followed-columns.json), in the order of the alphabet.
- An update that changes nothing followed leaves no entry.
- A change without a person is refused with `U0001`, also in a migration.
- People read it through a view that joins the table, so the policy hides what is not theirs:
  [`crm_app.lead_changes`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/views/leads/crm_app.lead_changes.sql).

## Between areas

An area does not read the tables of another. It has a copy of what it needs:

1. The owner writes the change to its own table, in the same transaction: [`crm.client_changed`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/functions/feed/crm.client_changed.sql).
2. A function in `…_feed` gives the waiting rows, with `for update skip locked`:
   [`client_changes_take`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/functions/feed/crm_feed.client_changes_take.sql).
3. A procedure in `…_internal` saves the copy, only when the version is newer:
   [`client_apply`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/delivery/procedures/clients/delivery_internal.client_apply.sql).

Taking and saving are one transaction. In C# there are three statements:
[`ClientFeed`](https://github.com/ambit-project/ambit.studio.app/blob/main/src/App.Delivery/Studio.Delivery.Api/Clients/ClientFeed.cs).
