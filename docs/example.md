# Ambit Studio, the example

A small CRM with projects and invoices, for a company that makes software and looks after domains and servers. It exists to show that
[an API made from PostgreSQL](../README.md) is enough for a whole system and not only for a list of products.

- **Pre-sales:** companies that somebody has found, hot or cold. Sales takes them and adds them to the CRM.
- **CRM:** companies, contacts, notes, leads on a board, offers, a calendar, a sales desk, reports and the history of changes.
- **Delivery:** projects of clients, their services and renewals.
- **Billing:** drafts, invoices, corrections and payments.
- **Marketing:** requests for campaigns and posts. Sales orders them, marketing makes them, and who ordered one accepts it.
- **Accounts:** roles, sessions and profiles with pictures.
- **Change history:** who changed what in every area, for the administrator.

It is at an early stage. How one operation goes from SQL to the screen is in [How it works](how-it-works.md).

## Parts

| Part | Role in the database | What it does |
|---|---|---|
| `src/App.Gateway` | `app` | the only way in from outside: pages, signing in, accounts, YARP. It also makes the API of marketing and of the history of changes |
| `src/App.Crm` | `app` | companies, leads, offers, activities, and [a narrower way in](#pre-sales-a-second-way-into-one-service) for pre-sales |
| `src/App.Delivery` | `app` | projects and their services |
| `src/App.Billing` | `app` | invoices, corrections and payments. Also who is late, on any day |
| `src/App.Jobs` | `app` | the worker: does in the background what takes time or may fail |
| `src/App.Mcp` | `app` | tools [for agents](#an-agent-on-behalf-of-a-person), made from the descriptions of the other services |
| `src/App.Pdf` | | draws PDF from HTML with [Fagus](https://github.com/nforst/fagus). It has no passwords and no way out to the internet |
| `src/Shared/App.SqlContract` | | makes the API from the catalog of the database. [Its rules](../src/Shared/App.SqlContract/README.md) |
| `src/Shared/App.Files` | | keeps files in any storage that speaks S3, here [RustFS](https://github.com/rustfs/rustfs) |
| `src/Shared/Studio.Shared` | | the database, sessions, health checks, telemetry, and copying from one service to another |
| `src/Seed` | `app_migrator` | sample data, added with the same procedures as in the application |
| `web` | | the front end in React, which the gateway serves |
| `db` | `app_migrator` | the changelog for Liquibase |

## What runs

```mermaid
flowchart LR
  B[Browser] --> G[gateway<br/>with marketing and audit<br/>7510]
  G --> CRM[crm]
  G --> D[delivery]
  G --> I[billing]
  G --> J[jobs<br/>the worker]
  A[Agent] --> G
  G --> T[mcp]
  T --> CRM & D & I
  J --> Q[[rabbitmq]]
  J --> P[pdf]
  J --> M[mailpit]
  G & CRM & J --> F[(rustfs<br/>files)]
  G & CRM & D & I & J & T --> DB[(postgres)]
```

All of it is in [one compose file](../infrastructure/docker-compose.yml). Only the gateway is meant for people. The other ports are open on this
computer alone, to look inside:

| Address | What is there |
|---|---|
| <http://localhost:7510> | the application |
| `localhost:7511` | PostgreSQL |
| <http://localhost:7512> | traces, metrics and logs, after `./start.sh --telemetry` |
| <http://localhost:7516/rustfs/console/> | the files |
| <http://localhost:7518> | the queues of RabbitMQ |
| <http://localhost:7519> | the mail that was sent |

## Sessions

```mermaid
sequenceDiagram
    participant B as Browser
    participant G as Gateway
    participant S as Service
    participant D as PostgreSQL
    B->>G: request with the session cookie
    G->>D: is there a session with this hash?
    G->>S: the same request with the hash instead of the cookie
    S->>D: who is it and what may they do?
    S-->>B: answer
```

- The browser has a random token in a cookie that scripts cannot read. The database has only its SHA-256.
- Each service asks the database by itself, so signing out or blocking a person works from the next request, everywhere.
- A profile shows where the person is signed in, the last sign-ins with the address and the browser, also the failed ones, and can end any
  of the sessions. Started with Docker on one computer, everybody has the address of the Docker network, because Docker hides the real one.
- The gateway throws away a hash that comes from outside, and accepts changes only from its own pages.

## Pictures

- The browser cuts a square out of the chosen file and makes it small, which also removes where the photo was taken. The gateway reads only
  the header and takes nothing but a JPEG of 256 × 256 pixels.
- The file goes to RustFS under a new key, then the row changes, and the old file is deleted after the commit. A failure in between leaves a
  file that nobody uses, never a row without its file.
- A logo of a company goes the same way through the CRM: a PNG or a JPEG of at most 800 × 400 pixels, no SVG, because it may have a script in it.
- The bucket is closed, and only the services read it. When RustFS is down, only the files are missing.

Look at the files on <http://localhost:7516/rustfs/console/>, as `studio` with the key `studio-app512`.

## From one service to the other

```mermaid
flowchart LR
  CRM -->|clients| Delivery
  CRM -->|clients with the tax number and address| Billing
  Delivery -->|charges| Billing
```

Winning the first lead of a company makes it a client. The same transaction writes the change to `crm.client_changes`, once for each service
that has a copy. A service looks there every 2 seconds, and takes the change and saves its own copy in one transaction, so nothing is lost or
done twice, and no queue is needed. The way in is one function in `crm_feed` or `delivery_feed`. In C# such a copy is
[three statements](../src/App.Billing/Studio.Billing.Api/Copies/ChargeFeed.cs). When something waits for longer than a minute, `/health/ready` of
that service says `Degraded`.

## Work in the background

Work that takes time and talks to something outside of the database, such as mail, is a task. A procedure orders it with
[`jobs.task_enqueue`](../db/changelog/jobs/functions/jobs.task_enqueue.sql) in its own transaction, so a task exists exactly when the change was
saved. They draw the PDF of an offer, send it by mail, and delete files that nobody needs.

```mermaid
flowchart LR
  P[procedure] -->|same transaction| T[(jobs.tasks)]
  T -->|relay| Q[[RabbitMQ]]
  Q --> W[worker]
  W -->|result, time, error| T
```

- **The state is only in the database.** RabbitMQ carries the number of the task and of the attempt. A message that comes twice, or late,
  starts nothing.
- **The relay marks a task as sent only after RabbitMQ has confirmed it.** Without RabbitMQ tasks wait, and no attempt is counted.
- **The database plans the next attempt:** after 30 seconds, then 2, 8 and 32 minutes. After five attempts the task stays as failed.
- **An administrator sees how it goes** on the page "Background tasks": [how many tasks of each kind](../db/changelog/jobs/views/jobs_app.task_kinds.sql)
  are done, failed and waiting, the last error, and how long an attempt takes. An attempt that was repeated is not a failure.
- **"Retry" gives a failed task [five more attempts](../db/changelog/jobs/procedures/jobs_app.task_retry.sql).** The worker first asks whether
  the work is still needed.
- **A worker that disappears loses its task after 3 minutes,** and the task starts again. Its late result is refused.
- A task may start twice, so what it does outside of the database has to allow that.

Look at the queues on <http://localhost:7518>, as `studio` with the password `app512`.

## An offer as PDF

- Approving an offer [freezes everything that is printed](../db/changelog/crm/functions/offers/crm.offer_content.sql), together with the logo
  of the company, and orders the PDF. A later change of the company or of its logo does not change the offer.
- The worker fills [a Liquid template](../src/App.Jobs/Studio.Jobs.Worker/Offers/Template/offer.liquid), and `App.Pdf` draws it. The page of
  the offer asks until it is ready.
- Back to a draft, the document is gone and its file is deleted, also when the worker was just drawing it.
- What people typed is never HTML in the template. A character that the font does not have, such as an emoji, is not left out in silence:
  the page says what to do.
- The file is given only to who sees the offer, because the database is asked on behalf of that person.

## An offer by mail

- Approving sends nothing. A person clicks "Send", and may first change the address, the subject and the text. The mail is a task, ordered in
  [the same transaction](../db/changelog/crm/procedures/offers/crm_app.offer_send.sql), so two clicks give one mail.
- The offer is sent when the mail server has taken the mail. Until then it is "Sending", and nothing else can be done with it.
- A server that does not answer is tried again. A wrong address is told at once, and the offer can be sent to another one.
- Between the click and the worker much time may pass. A mail does not go when
  [its lead was closed](../db/changelog/crm/functions/offers/crm.offer_mails_withdraw.sql) or the offer is out of date, and the page says why.
- That the server took the mail is saved [alone and first](../db/changelog/crm/procedures/offers/crm_internal.offer_mail_accepted.sql). A
  failure after that completes the offer later, without a second mail. Only a worker that dies between the two sends it again, because
  SMTP gives no way to ask.
- When the lead gets another owner in the meantime, the one who clicked does not see the offer any more, and cannot change it. The view shows
  it as sent anyway, and [the next change](../db/changelog/crm/functions/offers/crm.offer_lock.sql) writes the status down.

Here all mail goes to [Mailpit](https://github.com/axllent/mailpit), and no further. Read it on <http://localhost:7519>. For a real mail
server change the `MAIL_…` settings of `jobs` in [the compose file](../infrastructure/docker-compose.yml).

## What a client has to pay for

Finishing work and renewing a service write a row to `delivery.charges` in the same transaction. The same time of a service cannot be
charged twice: the table has an [exclusion constraint](../db/changelog/delivery/tables/20261230-02-create-charges.sql) on the range of days.
All monthly services of a month are renewed and charged by
[one statement](../db/changelog/delivery/procedures/services/delivery_app.services_renew_monthly.sql).

## Invoices and payments

> **This is an example, not a program for real invoices: it does not send them to KSeF.**

- A draft is made from everything that waits, one for each client and currency. Two people doing it at once do not make it twice.
- Issuing gives a number without gaps and writes down who sells and who buys. After that a trigger refuses every change, also from the owner
  of the tables. A mistake is put right with a correction.
- Payments cover the invoices that are due first. This is [counted by a query](../db/changelog/billing/functions/reports/billing.invoice_balances.sql)
  and never saved, so it cannot be out of date, and it also answers for any day in the past.
- Before a payment is saved, the window shows [which invoices it will cover](../db/changelog/billing/functions/reports/billing_app.payment_preview.sql).
  A test compares this with what the payment then does.

An invoice is printed from the browser, which can also save it as a PDF.

## Pre-sales, a second way into one service

```mermaid
stateDiagram-v2
    direction LR
    [*] --> New: pre-sales finds a company
    New --> Taken: sales takes it
    Taken --> New: released
    Taken --> Converted: a new company, or one already there
    New --> Rejected: with a reason
    Taken --> Rejected: with a reason
    Rejected --> New: restored
```

- **People from pre-sales see only prospects.** The permission of the CRM opens every company, contact and note, so they do not have it. Prospects have
  [their own public schema](../db/changelog/schemas) `presales_app`, their own address `/api/presales` and
  [their own permission](../src/App.Crm/Studio.Crm.Api/CrmApp.cs), in the same service and on the tables of the same area.
- **Two people cannot take the same one.** [The procedure](../db/changelog/crm/procedures/prospects/presales_app.prospect_take.sql) locks the row, and the
  slower one reads who was faster.
- **[Adding it to the CRM](../db/changelog/crm/procedures/prospects/presales_app.prospect_convert.sql)** calls the same procedure as the form of
  a company, in one transaction. When something is wrong with the company, the prospect stays as it was.
- A tax number that is already in the CRM is refused without saying whose it is. Only sales sees
  [companies with a similar name](../db/changelog/crm/functions/prospects/crm_app.companies_like_prospect.sql), and can link one of them.

## Marketing, a module without a service

```mermaid
stateDiagram-v2
    direction LR
    [*] --> New: sales orders
    New --> InProgress: marketing takes it
    InProgress --> InReview: with a result
    InReview --> InProgress: returned with a comment
    InReview --> Done: accepted
    Done --> [*]
```

- **It runs in the gateway,** because it is small and has no work of its own in the background. It has [its own schemas](../db/changelog/schemas/20261231-02-create-marketing.sql)
  and boundaries like every other area, and [one short file in C#](../src/App.Gateway/Studio.Gateway/Features/Modules/ModulesSetup.cs).
  Moving it to a service later would not change the database or the addresses.
- **The price:** the gateway does not start when the SQL of this module makes no valid API, and then nobody can sign in. A test makes the same API first.
- Anybody can reach the gateway, so loading the API again [needs a key](how-it-works.md#after-a-migration-on-a-server) there. `start.sh` has none,
  and starts the gateway again after the migrations.
- Only who ordered a request, or a manager, [accepts it](../db/changelog/marketing/procedures/marketing_app.request_accept.sql), returns it
  or cancels it. Another person from marketing can [take the work over](../db/changelog/marketing/procedures/marketing_app.request_take.sql),
  and the history shows it.
- The person who does the work adds files and links to it. When the work is handed in, they are frozen together with the text.
  A post is often published only after it was accepted, so [a link](../db/changelog/marketing/procedures/marketing_app.request_link_add.sql)
  can also be added to a request that is done.

**A file from a person is not trusted:**

- [What it is](../src/Shared/App.Files/FileKind.cs) is read from its beginning. Its name and the word of the browser do not count. Only PNG, JPEG
  and PDF are taken, up to 10 MB each and 10 for one request. Nobody looks for viruses in them.
- [The gateway](../src/App.Gateway/Studio.Gateway/Features/Marketing/AddRequestFile.cs) asks the database before it reads the file, and
  [the procedure](../db/changelog/marketing/procedures/marketing_internal.request_file_add.sql) checks everything again when the file is saved.
  It locks the request, so no file gets into work that is just being handed in.
- It is always given back [to be saved](../src/App.Gateway/Studio.Gateway/Features/Marketing/ReadRequestFile.cs), never as a page of our address.
  Only pictures have a preview.
- A deleted file goes from the list at once. The worker deletes it from the storage a moment later, so a storage that is down stops nobody.
- [An address](../db/changelog/marketing/functions/marketing.clean_address.sql) can start only with http or https, and has no password in it.
  The server never opens it.

## The history of everything

The page "Change history" shows each change in every area: who, when, which record, and each field before and after. From one change
there is a way to [all that was changed together with it](../db/changelog/audit/functions/audit_app.operation.sql), and to the whole
history of that record.

- **It only reads.** [One view](../db/changelog/audit/views/audit_app.changes.sql) has the changes of all tables, because
  [one function](logic-in-postgresql.md#the-history-of-changes) writes them all. A second view has the names of people.
- **The administrator sees the values of all areas here,** also amounts and names of clients, and still cannot open their pages: they get 403
  from the CRM, delivery, billing and marketing.
- **The database asks for the permission too.** Every service signs in with the same role, so without `audit.view` the view has no rows.
- A record from another area, such as the company of a lead, is shown as an id. The history does not look into the tables of the areas.
- It is the second module in the gateway, with the same price as marketing. Each of them
  [has its own permission](../src/App.Gateway/Studio.Gateway/Features/Modules/ModulesSetup.cs).

## An agent on behalf of a person

An agent such as Claude Code can ask the system questions and write down simple things: "what is overdue", "log the call with Oak and move the
lead to contacted". It speaks [MCP](https://modelcontextprotocol.io) with one address, `/mcp`.

Make a key in your profile, under **Keys for agents**, and give it to the agent:

```bash
claude mcp add --transport http ambit-studio http://localhost:7510/mcp --header "Authorization: Bearer $STUDIO_KEY"
```

- **Nobody writes the tools.** [`App.Mcp`](../src/App.Mcp/Studio.Mcp/Tools/ToolReader.cs) reads the OpenAPI documents of the services and takes the
  operations with `x-tool`, so [`@tool` in a comment of the database](how-it-works.md#reading) is enough. It passes the call on and has no rules
  of its own.
- **The agent may do what the person may.** The services ask the database whose key it is, and the policies of the tables do the rest. A sales
  person's agent does not see the leads of others.
- **The key works only there.** [The gateway](../src/App.Gateway/Studio.Gateway/Features/Agents/AgentAddress.cs) takes it at `/mcp` and nowhere else,
  and a session of a browser does not work at `/mcp`. The database knows only the hash. A key ends after 30, 90 or 365 days, when it is
  revoked, or when the person is blocked.
- **A key can only read,** and this is what the form offers first. Then the whole transaction is read only, so PostgreSQL refuses a change
  whatever the list of tools says.
- **Some things are never tools:** accounts, issuing and correcting invoices, payments, sending an offer to a client, deleting.
  [A test](../src/System/Studio.System.Tests/AgentTests.cs) has the whole list.
- **A refusal is a sentence.** The agent gets the same text as a person would, e.g. that somebody has changed the lead in the meantime.
- **The history says that it was an agent.** The person is the same, and next to the name there is "through an agent". Notes have no history,
  so a note from an agent looks like any other.
- **A list has at most 50 rows,** because an agent asks for as many as it may and pays for each of them.

**What the agent reads goes to the provider of its model,** also names, phones and notes of your clients. Decide as a company whether you want
this before people make keys. The same call sent twice can also add two notes, so let the agent ask you before each change.

## Who may do what in the database

- Everything belongs to `app_owner`, which cannot sign in. Only the migrations may act as it.
- The services sign in as `app`. It cannot read or change any table, and gets only views and procedures.
- Whatever is created in `crm_app`, `presales_app`, `delivery_app`, `billing_app`, `marketing_app`, `audit_app` or `jobs_app` is open to the services. Everything else stays closed until its own file opens it.
- None of the roles skips row-level security.

The roles are made by [`roles.sh`](../infrastructure/postgres/roles.sh), and [`RolesTests`](../src/Database/Studio.Database.Tests/RolesTests.cs) checks them.
[`BoundariesTests`](../src/Database/Studio.Database.Tests/BoundariesTests.cs) checks that no area uses the tables of another.
