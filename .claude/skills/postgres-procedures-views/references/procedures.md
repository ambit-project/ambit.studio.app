# Procedures

One procedure is one thing that a person does. Patterns to copy:

| When | Pattern |
|---|---|
| add | [`lead_create`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/procedures/leads/crm_app.lead_create.sql) |
| change fields | [`lead_update`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/procedures/leads/crm_app.lead_update.sql), with more fields [`company_update`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/procedures/companies/crm_app.company_update.sql) |
| change the state | [`lead_win`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/procedures/leads/crm_app.lead_win.sql) |
| delete | [`contact_delete`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/procedures/companies/crm_app.contact_delete.sql) |
| many rows in one statement | [`services_renew_monthly`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/delivery/procedures/services/delivery_app.services_renew_monthly.sql) |

## Order inside

1. **Permission.** `auth_internal.require_permission('…')`, first in `declare` when its result is needed, otherwise the first line of the
   body.
2. **Values from the form.** Clean them with helpers such as
   [`crm.clean_text`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/functions/crm.clean_text.sql). It removes spaces, checks the length and refuses with the field.
3. **Lock** the row and compare the version.
4. **Rules** that need the row: its state, whose it is, whether a value is taken.
5. **Nothing has changed? `return`.** The version stays, and the history has no empty entry.
6. **Write.** Then the new version: `select l.xmin::text::bigint into p_row_version …`.

A declaration runs from top to bottom, so steps 1 to 3 may be there, in this order.

## Parameters

PostgreSQL wants everything after a parameter with a default to have a default too. So the order is: required ones, `inout p_row_version`
or `out p_id`, then the ones with a default.

- The names are the API: `p_estimated_value` is the field `estimatedValue`.
- A parameter without a default is required in the client, but may still come as null. Refuse it with a text.
- Never a parameter that says who is asking.

## Locks and versions

A helper for each kind of thing, `<thing>_lock(p_id, p_row_version)`, returns the locked row. A second one, `open_<thing>_lock`, also
refuses
one that is closed: [`crm.open_lead_lock`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/functions/leads/crm.open_lead_lock.sql).

- `select … for update` waits for somebody who is just saving, and then sees their version. So of two people the second gets `U1901`.
- Two tables: always the same one first. In delivery it is the project, then the service:
  [`active_service_lock`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/delivery/functions/services/delivery.active_service_lock.sql).
- Many rows: `order by` before `for update`.
- No version when the result does not depend on what the person saw, as in
  [`note_delete`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/procedures/companies/crm_app.note_delete.sql).
  The lock stays.
- "Is there already one like this?" is not safe without a unique index. Ask, to give a good text, and let the index stop the second of two
  people.

## Refusals

```sql
raise exception 'A company with this tax number already exists.' using errcode = 'U1902', column = 'tax_id';
```

- Five characters: `U1`, the group (`0`, `3`, `4`, `9`), and the number. A new number is the next free one in its group.
- A row that is hidden and a row that is not there have the same text and code. A different answer would say that it exists.
- `U0001` is only for a program that forgot to set the person. The API does not translate it, so it is a `500`.
- One `raise` ends the call. There is no list of errors.

## The description

`comment on` under the definition is what the API says about the operation. Read the body again and write what a person cannot see in the
names:

```sql
-- Bad: the name already says it.
comment on procedure crm_app.lead_win is 'Procedure that wins a lead.';

-- Good.
comment on procedure crm_app.lead_reopen is 'Opens a won or lost lead again, in the stage from which it was closed. The reason of
    losing is cleared, and a sale leaves the sales report. The company stays a client.';
```

- What changes, also in other areas, and whether it can be undone.
- In which state it is allowed, and who may do it when the permission alone is not enough.
- What a field that is left out means, and whose `rowVersion` it is when it is not of the row itself.
- One to three plain sentences are usually enough. Longer only for codes and rules that nobody could guess.
- Names as in the API: `rowVersion`, not `p_row_version`. There are no comments on parameters, so an important one is described here.
- No names of tables or helpers, and nothing about how the data is protected. The document is public.
- When you change the body, read the description again. One that is not true is worse than none.

## Shared steps

A step used by several procedures is a **function in the schema with the tables**, such as
[`crm.lead_move`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/functions/leads/crm.lead_move.sql), which is the only place that changes a stage. It is not `security definer`, because it
is called by something that already runs as the owner. It has the fixed `search_path` like the others.

## Do not

- `save` with flags such as `p_is_new`. Two procedures say what happens, and each has its own permission.
- `exception when others`. It hides mistakes, and the service already translates what a table refuses.
- Call the network, wait, or do work that lasts longer than the 10 seconds given to the service.
