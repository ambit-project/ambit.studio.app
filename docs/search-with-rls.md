# Searching a table with row-level security

A table where each person sees only their own rows cannot use a trigram index for `ILIKE '%phrase%'`. This page shows how slow that is with a
million rows, four ways around it, and which one won. The table is [`crm.leads`](../db/changelog/crm/tables/20261230-02-create-leads.sql), and the
question is how to find a lead by its title or by the name of its company. "As it is" means the example before the change.

**In short:** keep the searched text in a separate table that only views can read, and let the application say whose leads it wants. Then the
first page takes about 1 ms for every person and phrase tested, also with ten million rows. The example now
works like this, see [How the example does it](#how-the-example-does-it). With its few leads it would not need to: it is there to show how.

- [Why the index is not used](#why-the-index-is-not-used)
- [What was tested](#what-was-tested)
- [How it was measured](#how-it-was-measured)
- [Results: the first page](#results-the-first-page)
- [Results: how many there are](#results-how-many-there-are)
- [The cost of writing, and the size](#the-cost-of-writing-and-the-size)
- [Ten million leads](#ten-million-leads)
- [Who could see too much](#who-could-see-too-much)
- [How the example does it](#how-the-example-does-it)
- [What to choose](#what-to-choose)

## Why the index is not used

It is a protection, not a mistake. PostgreSQL checks the policy of a table before the conditions of a query, because a condition could tell something
about hidden rows, for example with an error message. Only functions marked as `leakproof` may run earlier. The function behind `ILIKE` is not, and
[the documentation](https://www.postgresql.org/docs/18/rules-privileges.html) says what follows: such an index scan "cannot be selected" for a table
with row-level security.

Marking it as `leakproof` would need a superuser and would weaken the protection in the whole database, so it was not considered.

## What was tested

| Way | What it is |
|---|---|
| **0. As it is** | `ILIKE` on `crm.leads`, which has a policy. A trigram index on the title exists, to show that it is not used |
| **1. A separate table** | the searched text is in a table without a policy, with a trigram index. The view joins it with the protected table |
| **2. An index on the owner** | the database takes only the rows of the person, and looks for the phrase in them. Also with the policy written without `or` |
| **3. No policy** | the condition on the owner is in the view instead |

The search looks into two texts from two tables, and `or` between two tables cannot use both indexes. Way 1 was therefore tested in three forms: with
`or`, with a `union` of identifiers, and with **one text** made of the title and the name of the company:

```sql
create table crm.lead_search (
    lead_id      uuid primary key references crm.leads (id) on delete cascade,
    company_id   uuid not null,
    title        varchar(200) not null,
    company_name varchar(200) not null,
    search_text  text not null generated always as (title || E'\n' || company_name) stored
);
create index ix_lead_search_text on crm.lead_search using gin (search_text extensions.gin_trgm_ops);

-- In the view of leads. The policy of crm.leads still decides which rows come out.
join crm.lead_search as s on s.lead_id = l.id
```

A trigger on leads and one on companies keep it up to date in the same transaction. The last form also has **the owner given by the application**:
`and owner_id = '…'` for a sales person, and nothing for a manager. It shows nobody more, because the policy still applies. It only tells the planner
what it cannot guess from the policy.

## How it was measured

- **PostgreSQL 18.7** in its own container with default settings, with [the real changelog](../db/changelog.yaml) of this repository. The computer has a
  Ryzen 7 9700X, 30 GB of memory and an NVMe disk.
- **Invented data:** 1,000,000 leads, 200,000 companies and 200 sales people. Half of the people have more than 4,000 leads.
- **Three people ask:** a sales person with 301 leads, one with 49,985, and a manager who sees all of them.
- **Four phrases:** a rare one (129 leads), a common one (117,910), two characters, and one that nobody has.
- **As the service asks:** the role `app`, a read-only transaction, the person set for it, and a view with all columns of the list, the newest first,
  50 rows. The number of results is a separate question, as in the application.
- **The time** is planning and execution together, from `explain (analyze, buffers, timing off)`: the middle one of 7 runs after a warm-up, or of 3
  when one takes over 250 ms. A million leads fit in memory. Times below 1 ms say only "fast".
- **The number of results was compared.** All ways found the same for each person and phrase.

## Results: the first page

Searching by the title or the name of the company, in milliseconds. Those of 100 ms and more are bold. A manager gives no owner, so for them the last
way is the same as one text.

**A person with 301 leads**

| Way | rare | common | two characters | nobody has it |
|---|---|---|---|---|
| 0. as it is | 58 | **369** | **370** | 59 |
| 1. separate table, `or` | **159** | **389** | **371** | **161** |
| 1. separate table, `union` | 0.7 | **136** | **367** | 0.5 |
| 1. separate table, one text | 0.7 | **371** | **365** | 0.4 |
| 2. index on the owner | 58 | **369** | **366** | 60 |
| 2. the same, policy without `or` | 19 | **383** | **379** | 19 |
| 3. no policy, `or` | 54 | **366** | **370** | 60 |
| 3. no policy, one text | 0.7 | **375** | **369** | 0.3 |
| **1 and 2, the owner given** | 0.6 | 0.8 | 0.8 | 0.3 |

**A person with 49,985 leads**

| Way | rare | common | two characters | nobody has it |
|---|---|---|---|---|
| 0. as it is | 93 | 2.3 | 1.7 | 91 |
| 1. separate table, `or` | **209** | 2.8 | 2.1 | **210** |
| 1. separate table, `union` | 0.7 | **148** | **381** | 0.5 |
| 1. separate table, one text | 0.7 | 2.4 | 1.7 | 0.4 |
| 2. index on the owner | 91 | 2.4 | 1.6 | 92 |
| 2. the same, policy without `or` | 68 | 2.5 | 1.8 | 69 |
| 3. no policy, `or` | 91 | 2.3 | 1.7 | 93 |
| 3. no policy, one text | 0.7 | 2.4 | 1.7 | 0.3 |
| **1 and 2, the owner given** | 0.7 | 0.9 | 0.8 | 0.3 |

**A manager, all 1,000,000 leads**

| Way | rare | common | two characters | nobody has it |
|---|---|---|---|---|
| 0. as it is | **697** | 1.0 | 0.8 | **686** |
| 1. separate table, `or` | **1069** | 1.6 | 1.2 | **1072** |
| 1. separate table, `union` | 0.9 | **261** | **601** | 0.4 |
| 1. separate table, one text | 0.9 | 1.1 | 0.9 | 0.4 |
| 2. index on the owner | **680** | 1.0 | 0.8 | **683** |
| 2. the same, policy without `or` | **728** | 1.1 | 0.9 | **713** |
| 3. no policy, `or` | **688** | 1.1 | 0.9 | **689** |
| 3. no policy, one text | 0.9 | 1.1 | 0.9 | 0.3 |

- **Without help the database reads the whole table.** For a rare phrase that is up to 0.7 s for a manager.
- **`or` between two tables makes the separate table useless,** and even slower than nothing.
- **One text helps with a rare phrase, but not a person with few leads and a common one.** PostgreSQL does not know how many rows the policy
  lets through. It guesses that about half, goes from the newest lead and expects to fill the page soon. Here it read all the million leads to find 25. Removing
  the policy does not help, because the condition in the view is guessed in the same way.
- **With the owner given by the application this case takes 0.8 ms** instead of 371. This needs the index of way 2.
- **The policy without `or`** (`owner_id = any (…)`) helped only when the search looked into the title alone, and only for people with few leads.

**The same happens today without any phrase.** The first page of leads takes 64 ms for the person with 301 leads, because the database goes through
170,000 leads of others. With the owner given and the index it takes 0.3 ms.

## Results: how many there are

**A person with 301 leads**

| Way | rare | common | two characters | nobody has it |
|---|---|---|---|---|
| 0. as it is | 57 | 58 | 59 | 58 |
| 1. separate table, `or` | **139** | **137** | **137** | **139** |
| 1. separate table, `union` | 0.5 | **127** | **360** | 0.2 |
| 1. separate table, one text | 0.4 | **130** | **380** | 0.1 |
| 2. index on the owner | 55 | 59 | 57 | 57 |
| 2. the same, policy without `or` | 18 | 19 | 19 | 18 |
| 3. no policy, `or` | 53 | 60 | 61 | 58 |
| 3. no policy, one text | 0.4 | **129** | **373** | 0.1 |
| **1 and 2, the owner given** | 0.4 | 0.6 | 0.6 | 0.1 |

**A person with 49,985 leads**

| Way | rare | common | two characters | nobody has it |
|---|---|---|---|---|
| 0. as it is | 86 | 97 | 94 | 86 |
| 1. separate table, `or` | **174** | **175** | **175** | **177** |
| 1. separate table, `union` | 0.5 | **135** | **366** | 0.2 |
| 1. separate table, one text | 0.4 | **116** | **384** | 0.1 |
| 2. index on the owner | 84 | 85 | 82 | 85 |
| 2. the same, policy without `or` | 63 | 62 | 61 | 64 |
| 3. no policy, `or` | 85 | 85 | 84 | 86 |
| 3. no policy, one text | 0.4 | **117** | **378** | 0.1 |
| **1 and 2, the owner given** | 0.4 | 89 | **341** | 0.1 |

**A manager, all 1,000,000 leads**

| Way | rare | common | two characters | nobody has it |
|---|---|---|---|---|
| 0. as it is | **589** | **569** | **545** | **588** |
| 1. separate table, `or` | **822** | **796** | **780** | **818** |
| 1. separate table, `union` | 0.6 | **181** | **464** | 0.2 |
| 1. separate table, one text | 0.5 | **165** | **457** | 0.1 |
| 2. index on the owner | **600** | **574** | **553** | **586** |
| 2. the same, policy without `or` | **623** | **602** | **584** | **620** |
| 3. no policy, `or` | **597** | **574** | **551** | **597** |
| 3. no policy, one text | 0.5 | **165** | **472** | 0.1 |

Counting has to find every row, so a common phrase is slow in each way, and one text makes it slower for people who see little: 130 ms instead of 58.
With the owner given it is 0.6 ms. The example asks for the number only when somebody wants to know.

Two characters are less than a trigram, so no index helps with them.

## The cost of writing, and the size

The real procedures of the example, each call in its own transaction, the average in milliseconds:

| | As it is | 2. index on the owner | 1. table with the title | 1. one text |
|---|---|---|---|---|
| add a lead | 0.74 | 0.72 | 0.74 | 0.76 |
| change a title | 0.99 | 0.99 | 1.02 | 1.03 |
| rename a company with about 5 leads | 0.88 | 0.91 | 0.89 | 1.25 |
| rename a company with 5,000 leads | 1.06 | 1.07 | 1.07 | **149** |

The table of leads has 137 MB. One text adds 278 MB: 150 MB of the table, 85 MB of the trigram index and 43 MB of two other indexes. The index on
the owner adds 56 MB.

## Ten million leads

The same questions for as it is and for the winner, with ten times more leads and companies, and the same three people. The first page:

| Who and what | As it is | One text, the owner given |
|---|---|---|
| 301 leads, a rare phrase | 14.7 s | 0.7 ms |
| 301 leads, a common phrase | 14.5 s | 0.8 ms |
| 301 leads, no phrase, only the list | 2.5 s | 0.3 ms |
| 49,999 leads, a rare phrase | 14.8 s | 0.7 ms |
| 49,999 leads, a common phrase | 145 ms | 1.1 ms |
| a manager, a rare phrase | 19 s | 0.9 ms |
| a manager, a common phrase | 1.1 ms | 1.1 ms |

The first page of the winner does not depend on the size of the table. The slow times are less exact, from 3 runs that differed from question to
question: for a phrase that nobody has, the manager waited 50 s.

Counting stays slow where there is much to count: 3.9 s for a manager and a common phrase, against 5.5 s as it is. The table has 1.4 GB, and the one
text with its indexes 2.6 GB. Writing was not measured again.

## Who could see too much

- **The number of results is safe.** It is counted after the join with the protected table.
- **The role of the services cannot read the separate table.** `permission denied` was checked. Only views and functions of the owner read it.
- **The protection is a little weaker than in way 0.** Somebody who can run their own SQL as `app` could use an error message of a
  condition on the view to see the text of a hidden lead. This was tried, and it works. The API lets nobody do that: a person gives only the phrase. Whoever
  runs own SQL as `app` can also say that they are somebody else, so the policy would not stop them either.
- **The trap is in keeping the text up to date.** A trigger works with the rights of the person who changes the name of a company, and does not see the leads of
  others. It must update the separate table by its own `company_id`, without reading `crm.leads`. Otherwise the text of others stays old, which was also tried.
- **The same with the migration.** `force row level security` applies to the owner too, so a plain `insert … select from crm.leads` copies
  nothing, without an error. This was tried too.
- **Way 3 is the riskiest.** 28 views, functions and procedures of the example use `crm.leads`, and four policies of other tables lean on its policy. Each would have to remember
  the condition.

## How the example does it

| Part | Where |
|---|---|
| the table, and the index on the owner | [`20261231-04-add-lead-search.sql`](../db/changelog/crm/tables/20261231-04-add-lead-search.sql) |
| a new lead, a new title | [`crm.lead_search_keep.sql`](../db/changelog/crm/functions/leads/crm.lead_search_keep.sql). It locks the company with `for share`, so a lead added while somebody changes the name does not keep the old one |
| a new name of a company | [`crm.lead_search_rename.sql`](../db/changelog/crm/functions/companies/crm.lead_search_rename.sql), without reading `crm.leads` |
| leads from before the change | [`crm.leads_search.sql`](../db/changelog/crm/triggers/crm.leads_search.sql) turns `force` off for one transaction, and fills the table |
| the list | [`crm_app.leads.sql`](../db/changelog/crm/views/leads/crm_app.leads.sql), with `@search` on `search_text` |
| the owner, for the number of results | [`crm_app.leads_count.sql`](../db/changelog/crm/functions/leads/crm_app.leads_count.sql) sets it by itself for a person without `leads.all` |
| the owner, for the lists | `useLeadOwner` in [`leadQueries.ts`](../web/src/features/leads/leadQueries.ts) |

[`LeadSearchTests`](../src/App.Crm/Studio.Crm.Tests/Leads/LeadSearchTests.cs) checks who finds what, both names and titles after a change, that the
service cannot read the table, and that the indexes are used.

## What to choose

| When | What |
|---|---|
| the table has less than about 100,000 rows | nothing. Reading it all takes a few milliseconds, or a few tens |
| most people have few rows of a large table | an index on the owner and the date, and the owner given by the application. This helps also without a search |
| a phrase has to be found in a large table by somebody who sees all of it | also the separate table with one text |
| the text comes from a table without a policy | an ordinary trigram index, as in [Searching a list](logic-in-postgresql.md#searching-a-list) |

Read a plan, and not only the time: `explain (analyze, buffers)` as the role of the service and as a person with few rows. A manager alone would not
have shown the slowest case here.
