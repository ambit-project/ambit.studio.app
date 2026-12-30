# Tables

Pattern: [create-sales-actions](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/tables/20261230-05-create-sales-actions.sql) has everything below: constraints, indexes,
a policy, comments and a rollback.

## Types

| For | Type | Why |
|---|---|---|
| key | `uuid primary key default uuidv7()` | made anywhere, and still in the order of time, so the index stays compact |
| key of a dictionary | its code, `varchar(40)` | readable in every table that points to it, and never changes |
| moment | `timestamptz` | a `timestamp` does not say of which place |
| day | `date` | a day of an invoice has no hour |
| period | `daterange`, without its last day | the next one begins where this one ends, and `exclude` can compare them |
| amount | `numeric(19,4)` with `currency_code varchar(3)` | exact. `money` and `real` are not |
| text | `varchar(n)` | the length goes to the description of the API. A text without a length cannot be filtered or sorted in a list |
| code with a few values | `varchar(20)` and a `check` | an `enum` cannot lose a value |

`jsonb` is only for the history of changes. What a query has to read is a column.

**A `check` or a dictionary?** A `check` when the code of the program depends on the value: `stage`, `kind`, `status`. A table when only
people choose from
it, such as a country or an industry. It then has `code`, `name`, `position` and `is_active`, because an old value has to stay on old rows:
[create-dictionaries](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/tables/20261230-03-create-dictionaries.sql).

## Constraints

Name them, because the name goes to the log when a procedure forgot to check: `ck_<table>_<what>`, `ux_…` unique, `ex_…` exclude.
A foreign key may keep the name from PostgreSQL.

```sql
constraint ck_companies_name check (name = btrim(name) and name <> ''),
-- Both or neither: a closed lead has a date, and an open one has none.
constraint ck_leads_closed check ((stage in ('won', 'lost')) = (closed_at is not null)),
-- No two periods of one service may overlap.
constraint ex_charges_period exclude using gist (service_id extensions.gist_uuid_ops with =, period with &&)
```

- A value that may be missing and must be unique has a unique index with `where … is not null`.
- A person is a `uuid` without a foreign key to `auth.users`, because that table belongs to another area. Say so in a comment.
- A new rule that old rows may break is added as `not valid`:
  [create-charges](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/delivery/tables/20261230-02-create-charges.sql).

## Indexes

PostgreSQL makes one for a primary key and for `unique`, but **not for a foreign key**. Write an index for a query that exists:

| Query | Index |
|---|---|
| things of a person, newest first | `(user_id, happened_at desc)` |
| only open ones | `(lead_id, starts_at) where done_at is null` |
| a report over a period | `(closed_at) include (owner_id, estimated_value, currency_code) where stage = 'won'` |
| `ilike '%phrase%'` | `using gin (name extensions.gin_trgm_ops)` |

- A list needs its column of sorting together with `id`, as in `(name, id)`.
- **The trigram index does not work on a table with row-level security.** PostgreSQL may not run `ilike` before the policy. Search in a
  table without one:
  leads are found by the name of their company.
- `comment on index` when it is not obvious what it is for.

## Changing a table

In a new file. First what makes old rows correct, then the constraint:

1. `add column` that may be null, or has a default.
2. `update` for old rows. **A followed table needs a person for it,** because the trigger refuses a change by nobody. A default avoids this.
3. `alter column … set not null`, `add constraint`, and `drop default` when it was only for the old rows.
4. `--rollback` for each step, from the last one.

When a view or a procedure stands in the way, drop it in this file. Its own file makes it again only if that file has changed too.

Then `db/followed-columns.json`, or the trigger, as in [roles-and-rows.md](roles-and-rows.md#the-history-of-changes).
