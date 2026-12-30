# A small area to copy

`shop` has orders: one table with a policy, a lock, two procedures, a view, the history and a test. It is a whole database that works alone.

| You are | Copy |
|---|---|
| in Ambit Studio, or in a project made like it | `db/changelog/shop/`, and the test. The schemas, grants and folders in `changelog.yaml` go into new entries of your own files |
| in a new project | all of `db/` and `infrastructure/`. The `Dockerfile` makes an image with Liquibase and the changelog |

Then rename `shop` and `order`, the ids after `--changeset`, and the dates in the names of files.

| File | What it shows |
|---|---|
| [`create-orders`](db/changelog/shop/tables/20270101-01-create-orders.sql) | types, constraints with names, an index, a policy |
| [`order_lock`](db/changelog/shop/functions/shop.order_lock.sql) | the lock and the version, used by every procedure that changes a row |
| [`order_create`](db/changelog/shop/procedures/shop_app.order_create.sql) | values from a form, and an id without `returning` |
| [`order_ship`](db/changelog/shop/procedures/shop_app.order_ship.sql) | a change of state, which works once |
| [`orders`](db/changelog/shop/views/shop_app.orders.sql) | a list, without a condition on the person |
| [`orders_log`](db/changelog/shop/triggers/shop.orders_log.sql) | the history |
| [`create-schemas`](db/changelog/schemas/20270101-01-create-schemas.sql) | who may use what |
| [`ShopTests`](tests/ShopTests.cs) | each refusal, with the role of the service |

`auth.user_permissions` is only here so that the template works alone. Ambit Studio has accounts and roles instead.

The test uses the helpers from
[`Studio.Testing`](https://github.com/ambit-project/ambit.studio.app/blob/main/src/Shared/Studio.Testing/Database/TestDatabase.cs). In Ambit Studio take
`TestDatabase` instead of `ShopDatabase`, which only points at this folder.
