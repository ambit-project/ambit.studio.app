# Views and functions

| Need | Use |
|---|---|
| a list, a single row, a dictionary | a view |
| a value that changes the inside of the query: a year, a day, a phrase | a function |
| the number of rows found | a function `<list>_count`, asked only when somebody wants to know |
| the history of one thing | a view on `audit.change_log`, joined with the table |

A filter on a column of the result is **not** a reason for a function. A view has it for nothing.

## Views

Pattern: [`crm_app.leads`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/views/leads/crm_app.leads.sql).

- Name the columns, and give each table a short alias.
- `id` first. `xmin::text::bigint as row_version` last, when a procedure will ask for the version. A later column goes after it.
- `left join` to people and other things that may be missing. An inner join would hide the row.
- Leave a `varchar(n)` as it is. After `::text` it has no length, and the list loses its filter and its sorting.
- No `order by` and no `limit`. The request says it: one column, up or down, and then `id`. A different order needs a column of its own.

Filters are made from the types of the columns:

| Column | Filters |
|---|---|
| `uuid`, whole numbers, `varchar` up to 100 | `stage=`, `stageIn=a,b` |
| `boolean` | `isActive=` |
| `date` | `issuedOn=`, `issuedOnFrom=`, `issuedOnTo=` |
| `timestamptz`, `numeric`, whole numbers | `closedAtFrom=` (this or more), `closedAtTo=` (less than this) |
| with `@search` in its comment | all of them together in `q=` |

`…To` never includes the value itself, also for a day. For the whole of March ask `issuedOnFrom=2027-03-01&issuedOnTo=2027-04-01`.

So a condition that people filter by has to be a column. Add `is_late`, not a function `late_leads`.

## Functions

Pattern with a phrase: [`crm_app.companies_search`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/functions/companies/crm_app.companies_search.sql).

- `returns table (…)`, `stable`, `security definer`, the fixed `search_path`.
- In PL/pgSQL the types have to be exactly those from `returns table`, so there `c.name::text` is needed.
- Keep a number from the browser within limits: `limit greatest(1, least(p_limit, 50))`.
- `%` and `_` in a phrase are wildcards. Put a backslash before them, as the pattern does.
- **Filters that may be null** need `set plan_cache_mode = force_custom_plan`. Then the plan is made for the given values, and the missing
  filters disappear from
  it: [`crm_app.leads_count`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/functions/leads/crm_app.leads_count.sql).
- **A policy hides from the planner how few rows a person has.** On a large table give it the owner as a filter as well, as `leads_count` does and
  as the front end does for the list. The policy stays.
- A count has the same filters as its list. A test compares them, `TheListAndItsCountFindTheSame`. Add a new filter to both.
- **Views are made after functions.** A `language sql` function is checked when it is created, so on an empty database it cannot use a
  view of its own area. Read the tables.

## The description

The rules are [the same as for a procedure](procedures.md#the-description). Here say:

- **A view:** whose rows come back, the values of each code, what an empty field means, by what to filter, and what must not be added
  together, such as different currencies.
- **A function:** which question it answers, what happens without a parameter, whether the last day is included, and whose data it counts.

```sql
-- Bad.
comment on view crm_app.lead_stage_history is 'View with the history of stages.';

-- Good.
comment on view crm_app.lead_stage_history is 'How the leads that the person may see went through their stages, one row for each step.
    Filter by leadId. fromStage is empty in the first step, when the lead was added.';
```

## Days and time zones

A day is a day in Poland, whatever the time zone of the server. Turn the limits into moments and leave the column alone, so its index works:

```sql
where l.closed_at >= make_date(p_year, 1, 1)::timestamp at time zone 'Europe/Warsaw'
```

`date_trunc('month', l.closed_at) = …` in a condition reads the whole table.

## Reports

Pattern: [`crm_app.sales_by_month`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/functions/reports/crm_app.sales_by_month.sql). Steps in `with`, each with one job: the period, the
numbers, a calendar with every month, then window functions. Without the calendar a month with no sales would be missing, and `lag` would
compare
the wrong ones. `nullif(x, 0)` guards a division.

Do not save what can be counted. A balance is a query over invoices and payments:
[`billing.invoice_balances`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/billing/functions/reports/billing.invoice_balances.sql).
