# Tests

A rule in PL/pgSQL is checked by PostgreSQL only when its line runs. So every procedure has a test, on a real database: one container for
a project,
with the roles and the changelog from the repository. No mocks, and no transaction that is rolled back at the end.

**The tests share the database,** so each makes its own people, companies and leads, and looks only for them.

| What | Where |
|---|---|
| rules of an area | `src/App.<Area>/Studio.<Area>.Tests` |
| roles, owners, boundaries, history | `src/Database/Studio.Database.Tests` |
| helpers | `src/Shared/Studio.Testing`, and `Support/` in each project |

## With the role of the service

Call as `app`, never as `postgres`. A superuser skips row-level security and has every right, so the test would pass without the policy
and without
the grant.

```csharp
await using var anna = await SalesPerson.StartAsync(database);                  // a sales person
await using var ewa = await SalesPerson.StartAsync(database, "sales_manager");
var lead = await anna.AddLeadAsync();

await anna.Crm.CallAsync("crm_app.lead_win", ("id", lead), ("row_version", await anna.VersionAsync("leads", lead)));
Assert.Equal("won", await anna.StageAsync(lead));
```

`database.OpenAsync("postgres")` is only to look at tables that nobody may read, or to move a date back.

## What to test in a procedure

- [ ] it works, seen through the view that people use
- [ ] each refusal: `AssertCallRefusedAsync("U1036", "happened_at", "crm_app.action_log", …)` checks the code **and** the field
- [ ] an old version: `U1901`
- [ ] the row of somebody else: `U14xx`, and it has not changed
- [ ] the state that does not allow it: `U19xx`
- [ ] the limits: the last value that is good and the first that is not
- [ ] nothing changed: the same version, and no entry in the history
- [ ] the number in `PermissionsTests`, which calls every procedure without the permission

Pattern: [`LeadStagesTests`](https://github.com/ambit-project/ambit.studio.app/blob/main/src/App.Crm/Studio.Crm.Tests/Leads/LeadStagesTests.cs).

## Two people at once

Do not wait some time and hope. Open two connections, start a transaction in the first, call in the second, and wait until the database
says that it is
blocked. `database.WaitUntilBlockedAsync(second)` does it. Then commit the first and look at what the second got. Pattern:
[`ClientsTests`](https://github.com/ambit-project/ambit.studio.app/blob/main/src/App.Crm/Studio.Crm.Tests/Leads/ClientsTests.cs), `TwoSalesAtTheSameMomentMakeOneClient`.

## Through HTTP

A few are enough, because the library is the same for everything: [`CrmApiTests`](https://github.com/ambit-project/ambit.studio.app/blob/main/src/App.Crm/Studio.Crm.Tests/Api/CrmApiTests.cs). Every `GET` is called once by
`AssertEverythingAnswersAsync`. A new function with a required parameter has to get a value there.

## Does the test test?

For a rule about money, permissions or two people at once: break it on purpose, see the test fail, put it back. Often it is enough to
delete one line of SQL.

## Commands

```bash
dotnet test --project src/App.Crm/Studio.Crm.Tests        # after a change in one area
dotnet test --project src/Database/Studio.Database.Tests  # after any change in db/
dotnet csharpier format .
```
