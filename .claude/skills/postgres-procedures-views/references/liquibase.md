# Liquibase

## Two kinds of files

| | `tables/`, `schemas/` | `functions/`, `procedures/`, `views/`, `triggers/` |
|---|---|---|
| Name | `<yyyymmdd>-<nn>-<what>.sql` | `<schema>.<object>.sql` |
| Runs | once | again after each change |
| Change it later | never | in place |
| Inside | `create table`, `alter table`, data | only `create or replace`, and a `drop` before it when needed |
| `--rollback` | yes | no, the earlier version is in git |

A file that ran once:

```sql
--liquibase formatted sql

--changeset studio:20270115-01-add-tags splitStatements:false stripComments:false
--comment: Why, in a sentence or two.
set local role app_owner;
…
reset role;

--rollback drop table crm.tags;
```

A file that runs again:

```sql
--liquibase formatted sql

--changeset studio:procedure-crm-app-lead-win runOnChange:true splitStatements:false stripComments:false
--comment: Why, in a sentence or two.
set local role app_owner;

create or replace procedure crm_app.lead_win(…)
…

reset role;
```

- The id is the name of the file, or the kind and the name of the object with dashes. It is never used twice.
- `splitStatements:false` keeps a body with semicolons in one piece. `stripComments:false` keeps the comments in the database.
- One file is one transaction. When something fails, nothing of it stays.

## Order

[`changelog.yaml`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog.yaml) lists the folders: `auth` and `audit`, then for `crm`, `delivery` and `billing` in turn: tables, functions, views,
procedures,
triggers. Files in a folder run in the order of their names, and a new file needs no entry. **A new folder at this level does.** A folder
inside, such as `procedures/tags/`, does not.

So on an empty database:

- a view can use functions of its area, and a `language sql` function cannot use its views,
- a table cannot use anything from the folders after it,
- PL/pgSQL looks for names only when it runs, so procedures can call each other in any order.

**It has to work on an empty database and on one that is already there.** The tests check the first. `./start.sh` on your own checks the
second.

## Rights after a restored backup

Portabase restores a backup without owners and rights. Two files run in every migration because of it:

- [`rights/owner.sql`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/rights/owner.sql), the first one, gives everything back to `app_owner`.
- `rights/rights.sql`, the last one, takes all rights away and gives them again. It is not in the repository: the
  [`Dockerfile`](https://github.com/ambit-project/ambit.studio.app/blob/main/db/Dockerfile) makes it from every `grant` and `alter default privileges` outside of `tables/`.

So write these statements in lower case, from the beginning of a line, with the semicolon at the end of one, and never in `tables/`. Any
other right is gone after the next migration. `RestoredBackupTests` compares a restored database with the original.

## Traps

- **An edited dated file** stops the migrations everywhere else: `Validation Failed … checksum`. Put it back, and write a new one.
- **A `drop` in a dated file, of an object that has its own file.** That file does not run again, because it has not changed. Change it in
  the same commit,
  as [create-dictionaries](https://github.com/ambit-project/ambit.studio.app/blob/main/db/changelog/crm/tables/20261230-03-create-dictionaries.sql) did with `crm_app.companies`.
- **A deleted file** leaves its object, and the endpoint, in every database. Drop it in a new dated file.
- **A second object after a change of parameters.** `drop … if exists <name>(<old types>);` above the new version. Leave this line there:
  another database may still have the old one.
- **Data in a followed table** needs a person. Sample data is not in the changelog but in [`src/Seed`](https://github.com/ambit-project/ambit.studio.app/blob/main/src/Seed/Studio.Seed/SeedApp.cs), which uses the same procedures
  as people do.

`MigrationTests` runs everything twice, and the second time must change nothing.
