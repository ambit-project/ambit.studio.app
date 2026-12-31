# Database changes

How the database of [Ambit Studio](example.md) grew, step by step, from the oldest to the newest. A step says what people could do after it, and
which files were added then. The files are shown where they are now. At the end of each step
there is its commit, to check the source.

- **This is not the order of running.** That one is in [`changelog.yaml`](../db/changelog.yaml).
- **A step says when a file was created, not how it looks now.** Liquibase runs views, functions, procedures and triggers again after each change
  of their file. A file with tables or schemas runs once, so a later change is a new file. Step 17 is the only exception: it changed the old files too.
- **When you change the database, add your step at the end,** in the same pull request.

In short:

1. [A place for each area](#1-a-place-for-each-area)
2. [Accounts, signing in and a history of changes](#2-accounts-signing-in-and-a-history-of-changes)
3. [Companies, leads and activities](#3-companies-leads-and-activities)
4. [Safer changes of accounts](#4-safer-changes-of-accounts)
5. [Files in folders by topic](#5-files-in-folders-by-topic)
6. [The country, the industry and the size of a company](#6-the-country-the-industry-and-the-size-of-a-company)
7. [Open activities](#7-open-activities)
8. [Leads behind the sales report](#8-leads-behind-the-sales-report)
9. [What waits for a person](#9-what-waits-for-a-person)
10. [Projects and services for clients](#10-projects-and-services-for-clients)
11. [Profiles with pictures, sessions and sign-ins](#11-profiles-with-pictures-sessions-and-sign-ins)
12. [The SQL explains itself](#12-the-sql-explains-itself)
13. [Charges for finished work and for renewals](#13-charges-for-finished-work-and-for-renewals)
14. [Billing with its own copies, and the accountant](#14-billing-with-its-own-copies-and-the-accountant)
15. [Invoices, corrections and payments](#15-invoices-corrections-and-payments)
16. [Which invoices a payment will cover](#16-which-invoices-a-payment-will-cover)
17. [Three database roles instead of ten](#17-three-database-roles-instead-of-ten)
18. [What people in sales have done](#18-what-people-in-sales-have-done)
19. [Work in the background](#19-work-in-the-background)
20. [Offers for leads](#20-offers-for-leads)
21. [Offers as PDF, with the logo of the company](#21-offers-as-pdf-with-the-logo-of-the-company)
22. [Offers sent by mail](#22-offers-sent-by-mail)
23. [How the background work is doing](#23-how-the-background-work-is-doing)
24. [A responsible person for a company](#24-a-responsible-person-for-a-company)
25. [Requests for marketing](#25-requests-for-marketing)
26. [The history of everything for the administrator](#26-the-history-of-everything-for-the-administrator)

## 1. A place for each area

The database starts empty, with a separate place for people, history, sales and delivery. The schemas of billing came in step 14, and step
17 moved them to the same file. Services cannot use tables directly. They get only what is put in the public schemas.

**Added files:**

- Schemas:
  - [`20261230-01-create-schemas.sql`](../db/changelog/schemas/20261230-01-create-schemas.sql): a schema for the tables of each area, and others for what is public
  - [`20261230-02-create-extensions.sql`](../db/changelog/schemas/20261230-02-create-extensions.sql): the extensions of PostgreSQL that make searching inside a text fast and compare periods
  - [`20261230-03-grant-schemas.sql`](../db/changelog/schemas/20261230-03-grant-schemas.sql): who may use which schema

This step also has [`changelog.yaml`](../db/changelog.yaml), the order in which everything runs.

Commit: `17f5426`

## 2. Accounts, signing in and a history of changes

People have accounts with roles, and a role says what they may do. An administrator adds people, blocks them and gives temporary passwords.
Five wrong passwords pause signing in for a while. Every change of an account is written down: who made it, and from which value to which.
The hash of a password is never in the history.

**Added files:** 25, by topic.

<details>
<summary>The history of changes (2)</summary>

- Tables:
  - [`20261230-01-create-change-log.sql`](../db/changelog/audit/tables/20261230-01-create-change-log.sql): who changed what, from which value to which
- Functions: [`audit.log_change.sql`](../db/changelog/audit/functions/audit.log_change.sql)

</details>

<details>
<summary>Sessions and signing in (7)</summary>

- Functions: [`auth_internal.login_is_paused.sql`](../db/changelog/auth/functions/auth_internal.login_is_paused.sql), [`auth_internal.session_find.sql`](../db/changelog/auth/functions/auth_internal.session_find.sql), [`auth_internal.session_use.sql`](../db/changelog/auth/functions/auth_internal.session_use.sql), [`auth_internal.sign_in_find.sql`](../db/changelog/auth/functions/auth_internal.sign_in_find.sql)
- Procedures: [`auth_internal.session_end.sql`](../db/changelog/auth/procedures/auth_internal.session_end.sql), [`auth_internal.session_open.sql`](../db/changelog/auth/procedures/auth_internal.session_open.sql), [`auth_internal.sign_in_failed.sql`](../db/changelog/auth/procedures/auth_internal.sign_in_failed.sql)

</details>

<details>
<summary>People, roles and permissions (16)</summary>

- Tables:
  - [`20261230-01-create-users.sql`](../db/changelog/auth/tables/20261230-01-create-users.sql): people, their roles, what each role allows, sessions, and attempts to sign in
- Functions: [`auth_internal.account_check.sql`](../db/changelog/auth/functions/auth_internal.account_check.sql), [`auth_internal.account_list.sql`](../db/changelog/auth/functions/auth_internal.account_list.sql), [`auth_internal.account_lock.sql`](../db/changelog/auth/functions/auth_internal.account_lock.sql), [`auth_internal.actor_id.sql`](../db/changelog/auth/functions/auth_internal.actor_id.sql), [`auth_internal.has_permission.sql`](../db/changelog/auth/functions/auth_internal.has_permission.sql), [`auth_internal.require_administrator.sql`](../db/changelog/auth/functions/auth_internal.require_administrator.sql), [`auth_internal.require_permission.sql`](../db/changelog/auth/functions/auth_internal.require_permission.sql)
- Procedures: [`auth_internal.account_change.sql`](../db/changelog/auth/procedures/auth_internal.account_change.sql), [`auth_internal.account_create.sql`](../db/changelog/auth/procedures/auth_internal.account_create.sql), [`auth_internal.account_create_first.sql`](../db/changelog/auth/procedures/auth_internal.account_create_first.sql), [`auth_internal.account_set_active.sql`](../db/changelog/auth/procedures/auth_internal.account_set_active.sql), [`auth_internal.account_set_temporary_password.sql`](../db/changelog/auth/procedures/auth_internal.account_set_temporary_password.sql), [`auth_internal.own_password_change.sql`](../db/changelog/auth/procedures/auth_internal.own_password_change.sql)
- Triggers: [`auth.user_roles_log.sql`](../db/changelog/auth/triggers/auth.user_roles_log.sql), [`auth.users_log.sql`](../db/changelog/auth/triggers/auth.users_log.sql)

</details>

Commit: `2b130df`

## 3. Companies, leads and activities

Sales keeps companies, their contacts and notes, and leads with a value that go through stages. Activities, such as a call or a meeting, are
planned for a lead or a company. A sales person sees only their own leads, and a manager sees all of them. Winning a lead makes its company
a client. The same transaction saves a message about the new client, which other services take later. There is a calendar and a report of
sales by month.

**Added files:** 55, by topic.

<details>
<summary>Leads (18)</summary>

- Tables:
  - [`20261230-02-create-leads.sql`](../db/changelog/crm/tables/20261230-02-create-leads.sql): leads, the history of their stages, and activities, with the rules of who sees which rows
- Views: [`crm_app.lead_changes.sql`](../db/changelog/crm/views/leads/crm_app.lead_changes.sql), [`crm_app.lead_stage_history.sql`](../db/changelog/crm/views/leads/crm_app.lead_stage_history.sql), [`crm_app.leads.sql`](../db/changelog/crm/views/leads/crm_app.leads.sql), [`crm_app.leads_without_next_step.sql`](../db/changelog/crm/views/leads/crm_app.leads_without_next_step.sql)
- Functions: [`crm.check_lead_value.sql`](../db/changelog/crm/functions/leads/crm.check_lead_value.sql), [`crm.lead_lock.sql`](../db/changelog/crm/functions/leads/crm.lead_lock.sql), [`crm.lead_move.sql`](../db/changelog/crm/functions/leads/crm.lead_move.sql), [`crm.open_lead_lock.sql`](../db/changelog/crm/functions/leads/crm.open_lead_lock.sql), [`crm_app.leads_count.sql`](../db/changelog/crm/functions/leads/crm_app.leads_count.sql)
- Procedures: [`crm_app.lead_assign.sql`](../db/changelog/crm/procedures/leads/crm_app.lead_assign.sql), [`crm_app.lead_change_stage.sql`](../db/changelog/crm/procedures/leads/crm_app.lead_change_stage.sql), [`crm_app.lead_create.sql`](../db/changelog/crm/procedures/leads/crm_app.lead_create.sql), [`crm_app.lead_lose.sql`](../db/changelog/crm/procedures/leads/crm_app.lead_lose.sql), [`crm_app.lead_reopen.sql`](../db/changelog/crm/procedures/leads/crm_app.lead_reopen.sql), [`crm_app.lead_update.sql`](../db/changelog/crm/procedures/leads/crm_app.lead_update.sql), [`crm_app.lead_win.sql`](../db/changelog/crm/procedures/leads/crm_app.lead_win.sql)
- Triggers: [`crm.leads_log.sql`](../db/changelog/crm/triggers/crm.leads_log.sql)

</details>

<details>
<summary>Activities and the calendar (9)</summary>

- Views: [`crm_app.activities.sql`](../db/changelog/crm/views/activities/crm_app.activities.sql)
- Functions: [`crm.activity_check.sql`](../db/changelog/crm/functions/activities/crm.activity_check.sql), [`crm.open_activity_lock.sql`](../db/changelog/crm/functions/activities/crm.open_activity_lock.sql), [`crm_app.calendar.sql`](../db/changelog/crm/functions/activities/crm_app.calendar.sql)
- Procedures: [`crm_app.activity_complete.sql`](../db/changelog/crm/procedures/activities/crm_app.activity_complete.sql), [`crm_app.activity_create.sql`](../db/changelog/crm/procedures/activities/crm_app.activity_create.sql), [`crm_app.activity_delete.sql`](../db/changelog/crm/procedures/activities/crm_app.activity_delete.sql), [`crm_app.activity_update.sql`](../db/changelog/crm/procedures/activities/crm_app.activity_update.sql)
- Triggers: [`crm.activities_log.sql`](../db/changelog/crm/triggers/crm.activities_log.sql)

</details>

<details>
<summary>Companies, contacts and notes (20)</summary>

- Tables:
  - [`20261230-01-create-companies.sql`](../db/changelog/crm/tables/20261230-01-create-companies.sql): companies, their contacts, notes, and changes of clients that wait for other services
- Views: [`crm_app.clients.sql`](../db/changelog/crm/views/companies/crm_app.clients.sql), [`crm_app.companies.sql`](../db/changelog/crm/views/companies/crm_app.companies.sql), [`crm_app.company_changes.sql`](../db/changelog/crm/views/companies/crm_app.company_changes.sql), [`crm_app.contacts.sql`](../db/changelog/crm/views/companies/crm_app.contacts.sql), [`crm_app.notes.sql`](../db/changelog/crm/views/companies/crm_app.notes.sql)
- Functions: [`crm.clean_tax_id.sql`](../db/changelog/crm/functions/companies/crm.clean_tax_id.sql), [`crm.company_lock.sql`](../db/changelog/crm/functions/companies/crm.company_lock.sql), [`crm.contact_lock.sql`](../db/changelog/crm/functions/companies/crm.contact_lock.sql), [`crm_app.companies_count.sql`](../db/changelog/crm/functions/companies/crm_app.companies_count.sql), [`crm_app.companies_search.sql`](../db/changelog/crm/functions/companies/crm_app.companies_search.sql)
- Procedures: [`crm_app.company_create.sql`](../db/changelog/crm/procedures/companies/crm_app.company_create.sql), [`crm_app.company_update.sql`](../db/changelog/crm/procedures/companies/crm_app.company_update.sql), [`crm_app.contact_create.sql`](../db/changelog/crm/procedures/companies/crm_app.contact_create.sql), [`crm_app.contact_delete.sql`](../db/changelog/crm/procedures/companies/crm_app.contact_delete.sql), [`crm_app.contact_update.sql`](../db/changelog/crm/procedures/companies/crm_app.contact_update.sql), [`crm_app.note_create.sql`](../db/changelog/crm/procedures/companies/crm_app.note_create.sql), [`crm_app.note_delete.sql`](../db/changelog/crm/procedures/companies/crm_app.note_delete.sql)
- Triggers: [`crm.companies_log.sql`](../db/changelog/crm/triggers/crm.companies_log.sql), [`crm.contacts_log.sql`](../db/changelog/crm/triggers/crm.contacts_log.sql)

</details>

<details>
<summary>Reports and the home page (2)</summary>

- Functions: [`crm_app.dashboard.sql`](../db/changelog/crm/functions/reports/crm_app.dashboard.sql), [`crm_app.sales_by_month.sql`](../db/changelog/crm/functions/reports/crm_app.sales_by_month.sql)

</details>

<details>
<summary>Shared by the parts above (6)</summary>

- Views: [`auth_internal.people.sql`](../db/changelog/auth/views/auth_internal.people.sql), [`auth_internal.people_permissions.sql`](../db/changelog/auth/views/auth_internal.people_permissions.sql), [`crm_app.people.sql`](../db/changelog/crm/views/crm_app.people.sql)
- Functions: [`crm.check_sales_person.sql`](../db/changelog/crm/functions/crm.check_sales_person.sql), [`crm.clean_email.sql`](../db/changelog/crm/functions/crm.clean_email.sql), [`crm.clean_text.sql`](../db/changelog/crm/functions/crm.clean_text.sql)

</details>

**Changed:** a file with a grant for the history was removed in step 17.

Commit: `97f73a4`

## 4. Safer changes of accounts

A login can have only characters that look the same to everybody. Changes of accounts go one at a time, and the permission is checked after
waiting, so an administrator who has just been blocked cannot finish a change. The pause after wrong passwords also stops a change of a
password.

**Added files:**

- Functions: [`auth_internal.accounts_lock.sql`](../db/changelog/auth/functions/auth_internal.accounts_lock.sql)

**Changed:** every procedure that changes an account now begins with the new lock.

Commit: `b7fa855`

## 5. Files in folders by topic

Nothing new for people. The files of the CRM moved to folders such as `companies`, `leads` and `activities`. This document shows them where
they are now.

**Added files:** none.

Commit: `df8a04b`

## 6. The country, the industry and the size of a company

A company has a country, an industry and a size, chosen from lists. A tax number is checked by the rules of its country, so a company from
abroad can be saved too. Companies can be filtered and counted by all three.

**Added files:**

- Tables:
  - [`20261230-03-create-dictionaries.sql`](../db/changelog/crm/tables/20261230-03-create-dictionaries.sql): countries, industries and sizes to choose from, and three new columns of a company
- Views: [`crm_app.company_sizes.sql`](../db/changelog/crm/views/dictionaries/crm_app.company_sizes.sql), [`crm_app.countries.sql`](../db/changelog/crm/views/dictionaries/crm_app.countries.sql), [`crm_app.industries.sql`](../db/changelog/crm/views/dictionaries/crm_app.industries.sql)
- Functions: [`crm.check_company_codes.sql`](../db/changelog/crm/functions/companies/crm.check_company_codes.sql)

**Changed:** `company_create`, `company_update` and the views of companies and clients have the new fields, and `companies_count` has the
new filters.

Commits: `583177d`, `cac0016`

## 7. Open activities

The list of activities can show only what is still open, so what is late can stand above the calendar.

**Added files:** none.

**Changed:** the view [`crm_app.activities.sql`](../db/changelog/crm/views/activities/crm_app.activities.sql) says whether an activity is
open.

Commit: `9fa1338`

## 8. Leads behind the sales report

From a month of the sales report a person can go to the leads won in it. Leads can be counted by the time of closing and by the currency.

**Added files:** none.

**Changed:** [`crm_app.leads_count.sql`](../db/changelog/crm/functions/leads/crm_app.leads_count.sql) has the new filters.

Commit: `adba38c`

## 9. What waits for a person

The home page counts an activity as overdue from the moment it should have started, and not from the next day. A manager sees there the open
leads of the whole team.

**Added files:** none.

**Changed:** [`crm_app.dashboard.sql`](../db/changelog/crm/functions/reports/crm_app.dashboard.sql) counts in the new way.

Commit: `75ff62d`

## 10. Projects and services for clients

Delivery runs projects for clients. A project has a code, a leader, days and a state, and in it there are services: software, IT services,
cloud and domains. What is paid for by the month or year has a day of renewal, and there is a list of what has to be renewed soon. Clients
come from the CRM: the delivery service takes each change with a function in `crm_feed` and saves it in its own copy. A project for a new
client is added by a person.

**Added files:** 33, by topic.

<details>
<summary>Clients, copied from the CRM (6)</summary>

- Views: [`delivery_app.clients.sql`](../db/changelog/delivery/views/delivery_app.clients.sql)
- Functions: [`crm_feed.client_changes_take.sql`](../db/changelog/crm/functions/feed/crm_feed.client_changes_take.sql), [`crm_feed.client_changes_waiting.sql`](../db/changelog/crm/functions/feed/crm_feed.client_changes_waiting.sql), [`delivery_app.clients_count.sql`](../db/changelog/delivery/functions/clients/delivery_app.clients_count.sql), [`delivery_app.clients_search.sql`](../db/changelog/delivery/functions/clients/delivery_app.clients_search.sql)
- Procedures: [`delivery_internal.client_apply.sql`](../db/changelog/delivery/procedures/clients/delivery_internal.client_apply.sql)

</details>

<details>
<summary>Services and renewals (12)</summary>

- Views: [`delivery_app.project_services.sql`](../db/changelog/delivery/views/services/delivery_app.project_services.sql)
- Functions: [`delivery.active_service_lock.sql`](../db/changelog/delivery/functions/services/delivery.active_service_lock.sql), [`delivery.check_service.sql`](../db/changelog/delivery/functions/services/delivery.check_service.sql), [`delivery.open_project_check.sql`](../db/changelog/delivery/functions/services/delivery.open_project_check.sql), [`delivery.service_close.sql`](../db/changelog/delivery/functions/services/delivery.service_close.sql), [`delivery_app.renewals.sql`](../db/changelog/delivery/functions/services/delivery_app.renewals.sql)
- Procedures: [`delivery_app.service_add.sql`](../db/changelog/delivery/procedures/services/delivery_app.service_add.sql), [`delivery_app.service_cancel.sql`](../db/changelog/delivery/procedures/services/delivery_app.service_cancel.sql), [`delivery_app.service_finish.sql`](../db/changelog/delivery/procedures/services/delivery_app.service_finish.sql), [`delivery_app.service_renew.sql`](../db/changelog/delivery/procedures/services/delivery_app.service_renew.sql), [`delivery_app.service_update.sql`](../db/changelog/delivery/procedures/services/delivery_app.service_update.sql)
- Triggers: [`delivery.project_services_log.sql`](../db/changelog/delivery/triggers/delivery.project_services_log.sql)

</details>

<details>
<summary>Projects (12)</summary>

- Tables:
  - [`20261230-01-create-projects.sql`](../db/changelog/delivery/tables/20261230-01-create-projects.sql): copies of clients, projects, the history of their states, and services
- Views: [`delivery_app.project_changes.sql`](../db/changelog/delivery/views/projects/delivery_app.project_changes.sql), [`delivery_app.project_status_history.sql`](../db/changelog/delivery/views/projects/delivery_app.project_status_history.sql), [`delivery_app.projects.sql`](../db/changelog/delivery/views/projects/delivery_app.projects.sql)
- Functions: [`delivery.check_project.sql`](../db/changelog/delivery/functions/projects/delivery.check_project.sql), [`delivery.next_project_code.sql`](../db/changelog/delivery/functions/projects/delivery.next_project_code.sql), [`delivery.project_lock.sql`](../db/changelog/delivery/functions/projects/delivery.project_lock.sql), [`delivery_app.projects_count.sql`](../db/changelog/delivery/functions/projects/delivery_app.projects_count.sql)
- Procedures: [`delivery_app.project_change_status.sql`](../db/changelog/delivery/procedures/projects/delivery_app.project_change_status.sql), [`delivery_app.project_create.sql`](../db/changelog/delivery/procedures/projects/delivery_app.project_create.sql), [`delivery_app.project_update.sql`](../db/changelog/delivery/procedures/projects/delivery_app.project_update.sql)
- Triggers: [`delivery.projects_log.sql`](../db/changelog/delivery/triggers/delivery.projects_log.sql)

</details>

<details>
<summary>Shared by the parts above (3)</summary>

- Views: [`delivery_app.people.sql`](../db/changelog/delivery/views/delivery_app.people.sql)
- Functions: [`delivery.clean_text.sql`](../db/changelog/delivery/functions/delivery.clean_text.sql), [`delivery_app.dashboard.sql`](../db/changelog/delivery/functions/reports/delivery_app.dashboard.sql)

</details>

**Changed:** projects can also be filtered by whether they are open.

Commits: `bcc8056`, `ec21307`

## 11. Profiles with pictures, sessions and sign-ins

A person sees what they may do, where they are signed in, and the last attempts to sign in with the address and the browser. They can end a
session and set a picture. An administrator can see the profiles of all people.

**Added files:**

- Tables:
  - [`20261230-02-add-profiles.sql`](../db/changelog/auth/tables/20261230-02-add-profiles.sql): pictures of people, and the address and browser of each session and attempt to sign in
- Functions: [`auth_internal.is_open_session.sql`](../db/changelog/auth/functions/auth_internal.is_open_session.sql), [`auth_internal.own_avatar.sql`](../db/changelog/auth/functions/auth_internal.own_avatar.sql), [`auth_internal.profile_access.sql`](../db/changelog/auth/functions/auth_internal.profile_access.sql), [`auth_internal.profile_find.sql`](../db/changelog/auth/functions/auth_internal.profile_find.sql), [`auth_internal.profile_sessions.sql`](../db/changelog/auth/functions/auth_internal.profile_sessions.sql), [`auth_internal.profile_sign_ins.sql`](../db/changelog/auth/functions/auth_internal.profile_sign_ins.sql)
- Procedures: [`auth_internal.avatar_remove.sql`](../db/changelog/auth/procedures/auth_internal.avatar_remove.sql), [`auth_internal.own_avatar_set.sql`](../db/changelog/auth/procedures/auth_internal.own_avatar_set.sql), [`auth_internal.profile_sessions_end.sql`](../db/changelog/auth/procedures/auth_internal.profile_sessions_end.sql)

**Changed:** opening a session and a failed sign-in now also write down the browser.

Commit: `a09d5af`

## 12. The SQL explains itself

Nothing new for people. Comments in 27 files say why the code is written in this way.

**Added files:** none.

Commit: `f136e98`

## 13. Charges for finished work and for renewals

A charge for the client is written when one-time work is finished, when a service is renewed, and when a new service has a first period to
pay for. It is saved in the same transaction. The same time of a service cannot be charged twice. All monthly services of a month can be
renewed at once. A service paid for by the month or year must have a day of renewal.

**Added files:**

- Tables:
  - [`20261230-02-create-charges.sql`](../db/changelog/delivery/tables/20261230-02-create-charges.sql): what a client has to pay for, and for which period
- Views: [`delivery_app.charges.sql`](../db/changelog/delivery/views/services/delivery_app.charges.sql)
- Functions: [`delivery.billing_period.sql`](../db/changelog/delivery/functions/services/delivery.billing_period.sql), [`delivery.service_charge.sql`](../db/changelog/delivery/functions/charges/delivery.service_charge.sql)
- Procedures: [`delivery_app.services_renew_monthly.sql`](../db/changelog/delivery/procedures/services/delivery_app.services_renew_monthly.sql)

**Changed:** the procedures that add, finish and renew a service. A file that added an extension for periods was removed in step 17.

Commit: `f4c2fd3`

## 14. Billing with its own copies, and the accountant

Billing gets its own copies of clients and charges, so invoices can be made from them in the next step. The billing service takes changes
with the functions in `crm_feed` and `delivery_feed`, and saves them with the two procedures in `billing_internal`. A new role, the
accountant, may see and change billing, and a sales manager may see it. Each change of a client now waits separately for delivery and for
billing.

**Added files:** 13, by topic.

<details>
<summary>In billing and accounts (6)</summary>

- Tables:
  - [`20261230-01-create-copies.sql`](../db/changelog/billing/tables/20261230-01-create-copies.sql): copies of clients from the CRM and of charges from delivery
  - [`20261230-03-add-accountant.sql`](../db/changelog/auth/tables/20261230-03-add-accountant.sql): the role of the accountant, and who may see or change billing
- Views: [`billing_app.charges.sql`](../db/changelog/billing/views/billing_app.charges.sql), [`billing_app.clients.sql`](../db/changelog/billing/views/billing_app.clients.sql)
- Procedures: [`billing_internal.charge_apply.sql`](../db/changelog/billing/procedures/copies/billing_internal.charge_apply.sql), [`billing_internal.client_apply.sql`](../db/changelog/billing/procedures/copies/billing_internal.client_apply.sql)

</details>

<details>
<summary>What the CRM and delivery give to billing (7)</summary>

- Tables:
  - [`20261230-03-add-charges-taken.sql`](../db/changelog/delivery/tables/20261230-03-add-charges-taken.sql): when billing took a charge
  - [`20261230-04-add-client-consumers.sql`](../db/changelog/crm/tables/20261230-04-add-client-consumers.sql): changes of clients get separate rows for delivery and for billing
- Functions: [`crm.client_changed.sql`](../db/changelog/crm/functions/feed/crm.client_changed.sql), [`crm_feed.billing_client_changes_take.sql`](../db/changelog/crm/functions/feed/crm_feed.billing_client_changes_take.sql), [`crm_feed.billing_client_changes_waiting.sql`](../db/changelog/crm/functions/feed/crm_feed.billing_client_changes_waiting.sql), [`delivery_feed.charges_take.sql`](../db/changelog/delivery/functions/feed/delivery_feed.charges_take.sql), [`delivery_feed.charges_waiting.sql`](../db/changelog/delivery/functions/feed/delivery_feed.charges_waiting.sql)

</details>

**Changed:** a change of the tax number, the address, the country or the e-mail of a client now also goes to other services, and not only a
change of the name. A file with the schemas of billing was removed in step 17.

Commit: `badafe0`

## 15. Invoices, corrections and payments

An accountant makes drafts from charges that wait, changes them and issues invoices. Numbers have no gaps. The data of our own company have
to be entered first. An issued invoice never changes, so a mistake is put right with a correction, which is a separate document with its own
number. A charge can also be skipped, with a reason. Payments cover the invoices that are due first. There are reports of who has not paid
yet, and a statement for each client.

**Added files:** 42, by topic.

<details>
<summary>Payments, balances and reports (12)</summary>

- Views: [`billing_app.payments.sql`](../db/changelog/billing/views/billing_app.payments.sql), [`billing_app.sellers.sql`](../db/changelog/billing/views/billing_app.sellers.sql)
- Functions: [`billing.invoice_balances.sql`](../db/changelog/billing/functions/reports/billing.invoice_balances.sql), [`billing.payment_days.sql`](../db/changelog/billing/functions/billing.payment_days.sql), [`billing.today.sql`](../db/changelog/billing/functions/billing.today.sql), [`billing_app.client_statement.sql`](../db/changelog/billing/functions/reports/billing_app.client_statement.sql), [`billing_app.dashboard.sql`](../db/changelog/billing/functions/reports/billing_app.dashboard.sql), [`billing_app.invoices_count.sql`](../db/changelog/billing/functions/reports/billing_app.invoices_count.sql), [`billing_app.receivables.sql`](../db/changelog/billing/functions/reports/billing_app.receivables.sql)
- Procedures: [`billing_app.client_payment_days_set.sql`](../db/changelog/billing/procedures/payments/billing_app.client_payment_days_set.sql), [`billing_app.payment_add.sql`](../db/changelog/billing/procedures/payments/billing_app.payment_add.sql), [`billing_app.payment_withdraw.sql`](../db/changelog/billing/procedures/payments/billing_app.payment_withdraw.sql)

</details>

<details>
<summary>Charges that wait (6)</summary>

- Views: [`billing_app.waiting_clients.sql`](../db/changelog/billing/views/billing_app.waiting_clients.sql)
- Functions: [`billing.charge_lock.sql`](../db/changelog/billing/functions/charges/billing.charge_lock.sql), [`billing.charge_text.sql`](../db/changelog/billing/functions/charges/billing.charge_text.sql), [`billing.waiting_charges.sql`](../db/changelog/billing/functions/charges/billing.waiting_charges.sql)
- Procedures: [`billing_app.charge_restore.sql`](../db/changelog/billing/procedures/charges/billing_app.charge_restore.sql), [`billing_app.charge_skip.sql`](../db/changelog/billing/procedures/charges/billing_app.charge_skip.sql)

</details>

<details>
<summary>Drafts, invoices and corrections (24)</summary>

- Tables:
  - [`20261230-02-create-invoices.sql`](../db/changelog/billing/tables/20261230-02-create-invoices.sql): our own company, days to pay, skipped charges, rates of VAT, invoices with lines and numbers, and payments
- Views: [`billing_app.invoice_lines.sql`](../db/changelog/billing/views/invoices/billing_app.invoice_lines.sql), [`billing_app.invoice_parties.sql`](../db/changelog/billing/views/invoices/billing_app.invoice_parties.sql), [`billing_app.invoice_vat.sql`](../db/changelog/billing/views/invoices/billing_app.invoice_vat.sql), [`billing_app.invoices.sql`](../db/changelog/billing/views/invoices/billing_app.invoices.sql), [`billing_app.vat_rates.sql`](../db/changelog/billing/views/invoices/billing_app.vat_rates.sql)
- Functions: [`billing.check_line.sql`](../db/changelog/billing/functions/invoices/billing.check_line.sql), [`billing.clean_text.sql`](../db/changelog/billing/functions/billing.clean_text.sql), [`billing.draft_lock.sql`](../db/changelog/billing/functions/invoices/billing.draft_lock.sql), [`billing.draft_recalculate.sql`](../db/changelog/billing/functions/invoices/billing.draft_recalculate.sql), [`billing.line_invoice.sql`](../db/changelog/billing/functions/invoices/billing.line_invoice.sql), [`billing.line_net_before.sql`](../db/changelog/billing/functions/invoices/billing.line_net_before.sql), [`billing.next_invoice_number.sql`](../db/changelog/billing/functions/invoices/billing.next_invoice_number.sql), [`billing.refuse_issued.sql`](../db/changelog/billing/functions/invoices/billing.refuse_issued.sql)
- Procedures: [`billing_app.draft_delete.sql`](../db/changelog/billing/procedures/drafts/billing_app.draft_delete.sql), [`billing_app.draft_line_add.sql`](../db/changelog/billing/procedures/drafts/billing_app.draft_line_add.sql), [`billing_app.draft_line_change.sql`](../db/changelog/billing/procedures/drafts/billing_app.draft_line_change.sql), [`billing_app.draft_line_remove.sql`](../db/changelog/billing/procedures/drafts/billing_app.draft_line_remove.sql), [`billing_app.drafts_prepare.sql`](../db/changelog/billing/procedures/drafts/billing_app.drafts_prepare.sql), [`billing_app.invoice_correct.sql`](../db/changelog/billing/procedures/invoices/billing_app.invoice_correct.sql), [`billing_app.invoice_issue.sql`](../db/changelog/billing/procedures/invoices/billing_app.invoice_issue.sql), [`billing_app.seller_change.sql`](../db/changelog/billing/procedures/invoices/billing_app.seller_change.sql)
- Triggers: [`billing.history.sql`](../db/changelog/billing/triggers/billing.history.sql), [`billing.invoices.sql`](../db/changelog/billing/triggers/billing.invoices.sql)

</details>

**Changed:** the charges in billing now say whether they wait, are on a draft, are invoiced or were skipped. Invoices can be searched by
number and client. A file with a grant was removed in step 17.

Commits: `345235f`, `352d607`

## 16. Which invoices a payment will cover

Before a payment is saved, the accountant sees which invoices it would cover and how much would be left. Payments can be searched, counted
and filtered by whether they were withdrawn.

**Added files:**

- Functions: [`billing_app.payment_preview.sql`](../db/changelog/billing/functions/reports/billing_app.payment_preview.sql), [`billing_app.payments_count.sql`](../db/changelog/billing/functions/reports/billing_app.payments_count.sql)

**Changed:** the view [`billing_app.payments.sql`](../db/changelog/billing/views/billing_app.payments.sql) has a status and a search.

Commit: `c5f35e9`

## 17. Three database roles instead of ten

Nothing new for people. One role owns everything in the database, one runs the migrations, and one is for the gateway and the services.
Before, each area had its own owner and each service its own login. That no area uses the tables of another is now checked by tests.

**Added files:** none. Four files from steps 3, 13, 14 and 15 were removed: two with grants that one owner does not need, and two whose
schemas and extension are now in the first files of step 1.

**Changed:** almost every file, because each of them names the role that owns its objects.

Commit: `28454eb`

## 18. What people in sales have done

Calls, e-mails and meetings that took place are written down as actions, apart from plans in the calendar. A completed call or meeting with
a company becomes an action by itself. A manager sees the work of each person between two days, next to the same time before, and a sales
person sees their own. When a person chooses a company, their recent ones are suggested first, and then the newest.

**Added files:**

- Tables:
  - [`20261230-05-create-sales-actions.sql`](../db/changelog/crm/tables/20261230-05-create-sales-actions.sql): calls, e-mails and meetings that took place, and the recent companies of each person
- Views: [`crm_app.sales_actions.sql`](../db/changelog/crm/views/actions/crm_app.sales_actions.sql)
- Functions: [`crm.action_add.sql`](../db/changelog/crm/functions/actions/crm.action_add.sql), [`crm.company_of.sql`](../db/changelog/crm/functions/crm.company_of.sql), [`crm.company_remember.sql`](../db/changelog/crm/functions/actions/crm.company_remember.sql), [`crm_app.actions_by_person.sql`](../db/changelog/crm/functions/reports/crm_app.actions_by_person.sql), [`crm_app.companies_recent.sql`](../db/changelog/crm/functions/actions/crm_app.companies_recent.sql)
- Procedures: [`crm_app.action_delete.sql`](../db/changelog/crm/procedures/actions/crm_app.action_delete.sql), [`crm_app.action_log.sql`](../db/changelog/crm/procedures/actions/crm_app.action_log.sql), [`crm_app.company_choose.sql`](../db/changelog/crm/procedures/actions/crm_app.company_choose.sql)
- Triggers: [`crm.sales_actions_log.sql`](../db/changelog/crm/triggers/crm.sales_actions_log.sql)

**Changed:** [`crm_app.activity_complete.sql`](../db/changelog/crm/procedures/activities/crm_app.activity_complete.sql) also writes the
action, and for a follow-up it asks how it was done.

Commits: `1a1b4b4`, `809b498`

## 19. Work in the background

A procedure can order a task that takes time. The order is a part of its transaction, so when the change is undone, the task is gone too.
Each attempt is written down, a failed one is repeated after a pause, and a task of a lost worker starts again. At this step there is no
kind of task yet.

**Added files:**

- Schemas:
  - [`20261230-04-create-jobs.sql`](../db/changelog/schemas/20261230-04-create-jobs.sql): the area for work in the background
- Tables:
  - [`20261230-01-create-tasks.sql`](../db/changelog/jobs/tables/20261230-01-create-tasks.sql): kinds of tasks, tasks, and each attempt to do one
- Functions: [`jobs.task_enqueue.sql`](../db/changelog/jobs/functions/jobs.task_enqueue.sql), [`jobs_internal.task_start.sql`](../db/changelog/jobs/functions/jobs_internal.task_start.sql), [`jobs_internal.tasks_take.sql`](../db/changelog/jobs/functions/jobs_internal.tasks_take.sql), [`jobs_internal.tasks_waiting.sql`](../db/changelog/jobs/functions/jobs_internal.tasks_waiting.sql)
- Procedures: [`jobs_internal.task_fail.sql`](../db/changelog/jobs/procedures/jobs_internal.task_fail.sql), [`jobs_internal.task_finish.sql`](../db/changelog/jobs/procedures/jobs_internal.task_finish.sql), [`jobs_internal.task_published.sql`](../db/changelog/jobs/procedures/jobs_internal.task_published.sql)

Commit: `ac4b166`

## 20. Offers for leads

Sales prepares an offer for a lead: a number, lines with prices, and a day until which it is valid. An offer goes from a draft to approved,
sent, and then won or lost. Winning an offer wins its lead with the value of the offer. Whoever sees a lead sees its offers.

**Added files:** 27, by topic.

<details>
<summary>Steps of an offer (13)</summary>

- Functions: [`crm.offer_move.sql`](../db/changelog/crm/functions/offers/crm.offer_move.sql), [`crm.offer_valid_check.sql`](../db/changelog/crm/functions/offers/crm.offer_valid_check.sql)
- Procedures: [`crm_app.offer_approve.sql`](../db/changelog/crm/procedures/offers/crm_app.offer_approve.sql), [`crm_app.offer_change.sql`](../db/changelog/crm/procedures/offers/crm_app.offer_change.sql), [`crm_app.offer_create.sql`](../db/changelog/crm/procedures/offers/crm_app.offer_create.sql), [`crm_app.offer_delete.sql`](../db/changelog/crm/procedures/offers/crm_app.offer_delete.sql), [`crm_app.offer_line_add.sql`](../db/changelog/crm/procedures/offers/crm_app.offer_line_add.sql), [`crm_app.offer_line_change.sql`](../db/changelog/crm/procedures/offers/crm_app.offer_line_change.sql), [`crm_app.offer_line_remove.sql`](../db/changelog/crm/procedures/offers/crm_app.offer_line_remove.sql), [`crm_app.offer_lose.sql`](../db/changelog/crm/procedures/offers/crm_app.offer_lose.sql), [`crm_app.offer_mark_sent.sql`](../db/changelog/crm/procedures/offers/crm_app.offer_mark_sent.sql), [`crm_app.offer_reopen.sql`](../db/changelog/crm/procedures/offers/crm_app.offer_reopen.sql), [`crm_app.offer_win.sql`](../db/changelog/crm/procedures/offers/crm_app.offer_win.sql)

</details>

<details>
<summary>Tables, lists and checks (14)</summary>

- Tables:
  - [`20261230-06-create-offers.sql`](../db/changelog/crm/tables/20261230-06-create-offers.sql): offers, their lines, and the last number used in a year
- Views: [`crm_app.offer_changes.sql`](../db/changelog/crm/views/offers/crm_app.offer_changes.sql), [`crm_app.offer_lines.sql`](../db/changelog/crm/views/offers/crm_app.offer_lines.sql), [`crm_app.offers.sql`](../db/changelog/crm/views/offers/crm_app.offers.sql)
- Functions: [`crm.check_offer_line.sql`](../db/changelog/crm/functions/offers/crm.check_offer_line.sql), [`crm.check_valid_until.sql`](../db/changelog/crm/functions/offers/crm.check_valid_until.sql), [`crm.line_offer.sql`](../db/changelog/crm/functions/offers/crm.line_offer.sql), [`crm.next_offer_number.sql`](../db/changelog/crm/functions/offers/crm.next_offer_number.sql), [`crm.offer_lock.sql`](../db/changelog/crm/functions/offers/crm.offer_lock.sql), [`crm.offer_recalculate.sql`](../db/changelog/crm/functions/offers/crm.offer_recalculate.sql), [`crm.open_offer_lock.sql`](../db/changelog/crm/functions/offers/crm.open_offer_lock.sql), [`crm.today.sql`](../db/changelog/crm/functions/crm.today.sql), [`crm_app.offers_count.sql`](../db/changelog/crm/functions/offers/crm_app.offers_count.sql)
- Triggers: [`crm.offers_log.sql`](../db/changelog/crm/triggers/crm.offers_log.sql)

</details>

Commit: `3654a11`

## 21. Offers as PDF, with the logo of the company

Approving an offer freezes what is printed on it and orders a PDF. When the offer goes back to a draft, the file is deleted. A company can
have a logo, and offers approved with an old logo keep it.

**Added files:**

- Schemas:
  - [`20261230-05-create-crm-internal.sql`](../db/changelog/schemas/20261230-05-create-crm-internal.sql): what the CRM gives to its own code that works with files, and to the worker
- Tables:
  - [`20261230-02-add-offer-tasks.sql`](../db/changelog/jobs/tables/20261230-02-add-offer-tasks.sql): three kinds of tasks: draw a PDF, delete a PDF, delete a logo
  - [`20261230-07-create-offer-documents.sql`](../db/changelog/crm/tables/20261230-07-create-offer-documents.sql): which file is the logo of a company, and which is the PDF of an offer
- Functions: [`crm.logo_change.sql`](../db/changelog/crm/functions/files/crm.logo_change.sql), [`crm.logo_forget.sql`](../db/changelog/crm/functions/files/crm.logo_forget.sql), [`crm.offer_content.sql`](../db/changelog/crm/functions/offers/crm.offer_content.sql), [`crm.offer_document_forget.sql`](../db/changelog/crm/functions/offers/crm.offer_document_forget.sql), [`crm.offer_document_order.sql`](../db/changelog/crm/functions/offers/crm.offer_document_order.sql), [`crm_internal.offer_document_read.sql`](../db/changelog/crm/functions/offers/crm_internal.offer_document_read.sql), [`crm_internal.offer_file.sql`](../db/changelog/crm/functions/offers/crm_internal.offer_file.sql), [`jobs.task_error.sql`](../db/changelog/jobs/functions/jobs.task_error.sql)
- Procedures: [`crm_app.company_logo_remove.sql`](../db/changelog/crm/procedures/files/crm_app.company_logo_remove.sql), [`crm_internal.company_logo_set.sql`](../db/changelog/crm/procedures/files/crm_internal.company_logo_set.sql), [`crm_internal.offer_document_drawn.sql`](../db/changelog/crm/procedures/offers/crm_internal.offer_document_drawn.sql)

**Changed:** `offer_approve` and `offer_reopen` order and forget the PDF, and the list of offers says whether it is ready. A task can end at
once when another attempt would not help.

Commit: `f405952`

## 22. Offers sent by mail

A person sends an approved offer to the client by mail, and may first change the address, the subject and the text. The offer counts as sent
when the mail server has taken the mail. While it is being sent, the offer cannot change.

**Added files:**

- Tables:
  - [`20261231-01-add-mail-task.sql`](../db/changelog/jobs/tables/20261231-01-add-mail-task.sql): a kind of task: send an offer by mail
  - [`20261231-01-create-offer-mails.sql`](../db/changelog/crm/tables/20261231-01-create-offer-mails.sql): mails with offers, as the person wrote them
- Functions: [`crm.offer_is_sending.sql`](../db/changelog/crm/functions/offers/crm.offer_is_sending.sql), [`crm.offer_sent.sql`](../db/changelog/crm/functions/offers/crm.offer_sent.sql), [`crm_internal.offer_mail_read.sql`](../db/changelog/crm/functions/offers/crm_internal.offer_mail_read.sql)
- Procedures: [`crm_app.offer_send.sql`](../db/changelog/crm/procedures/offers/crm_app.offer_send.sql), [`crm_internal.offer_mail_accepted.sql`](../db/changelog/crm/procedures/offers/crm_internal.offer_mail_accepted.sql), [`crm_internal.offer_mail_sent.sql`](../db/changelog/crm/procedures/offers/crm_internal.offer_mail_sent.sql)

**Changed:** the list of offers shows that a mail is being sent, and why it failed.

Commit: `8d76b2c`

## 23. How the background work is doing

An administrator sees how many tasks of each kind are done, waiting and failed, and can let a failed one be tried again. A mail with an
offer does not go when its lead was closed in the meantime or the offer is out of date.

**Added files:**

- Schemas:
  - [`20261231-01-create-jobs-app.sql`](../db/changelog/schemas/20261231-01-create-jobs-app.sql): what the administrator sees of the work in the background
- Tables:
  - [`20261231-01-add-jobs-permissions.sql`](../db/changelog/auth/tables/20261231-01-add-jobs-permissions.sql): the administrator may see background tasks and try them again
  - [`20261231-02-add-mail-withdrawal.sql`](../db/changelog/crm/tables/20261231-02-add-mail-withdrawal.sql): when a mail was withdrawn because its lead was closed
  - [`20261231-02-add-retries.sql`](../db/changelog/jobs/tables/20261231-02-add-retries.sql): a failed task can be tried again
- Views: [`jobs_app.failed_tasks.sql`](../db/changelog/jobs/views/jobs_app.failed_tasks.sql), [`jobs_app.task_kinds.sql`](../db/changelog/jobs/views/jobs_app.task_kinds.sql)
- Functions: [`crm.offer_mails_withdraw.sql`](../db/changelog/crm/functions/offers/crm.offer_mails_withdraw.sql)
- Procedures: [`jobs_app.task_retry.sql`](../db/changelog/jobs/procedures/jobs_app.task_retry.sql)

**Changed:** closing a lead withdraws its mails that have not gone.

Commit: `1601d94`

## 24. A responsible person for a company

A manager can give any company to anybody in sales. A sales person can take a free one and give up their own. Companies that were already
there have nobody. Leads and activities stay with their people.

**Added files:**

- Tables:
  - [`20261231-03-add-company-responsible.sql`](../db/changelog/crm/tables/20261231-03-add-company-responsible.sql): who is responsible for a company
- Procedures: [`crm_app.company_assign.sql`](../db/changelog/crm/procedures/companies/crm_app.company_assign.sql)

**Changed:** a new company can have the person from the start, and companies can be filtered and counted by it.

Commit: `ccbf996`

## 25. Requests for marketing

Sales orders a campaign or a post from marketing. Somebody with the new marketing role takes the request, does the work and hands in the
result. The person who ordered it, or a manager, accepts it or sends it back with a comment. A request that is not finished can be
cancelled, and another person from marketing can take the work over.

**Added files:** 22, by topic.

<details>
<summary>Steps of a request (10)</summary>

- Functions: [`marketing.check_orderer.sql`](../db/changelog/marketing/functions/marketing.check_orderer.sql), [`marketing.check_status.sql`](../db/changelog/marketing/functions/marketing.check_status.sql), [`marketing.request_move.sql`](../db/changelog/marketing/functions/marketing.request_move.sql)
- Procedures: [`marketing_app.request_accept.sql`](../db/changelog/marketing/procedures/marketing_app.request_accept.sql), [`marketing_app.request_cancel.sql`](../db/changelog/marketing/procedures/marketing_app.request_cancel.sql), [`marketing_app.request_create.sql`](../db/changelog/marketing/procedures/marketing_app.request_create.sql), [`marketing_app.request_return.sql`](../db/changelog/marketing/procedures/marketing_app.request_return.sql), [`marketing_app.request_submit.sql`](../db/changelog/marketing/procedures/marketing_app.request_submit.sql), [`marketing_app.request_take.sql`](../db/changelog/marketing/procedures/marketing_app.request_take.sql), [`marketing_app.request_update.sql`](../db/changelog/marketing/procedures/marketing_app.request_update.sql)

</details>

<details>
<summary>Tables, lists and checks (12)</summary>

- Schemas:
  - [`20261231-02-create-marketing.sql`](../db/changelog/schemas/20261231-02-create-marketing.sql): the area for requests, and its public part
- Tables:
  - [`20261231-01-create-requests.sql`](../db/changelog/marketing/tables/20261231-01-create-requests.sql): requests, and the history of their states with comments
  - [`20261231-02-add-marketing.sql`](../db/changelog/auth/tables/20261231-02-add-marketing.sql): the role for marketing, and who may order, make and accept requests
- Views: [`marketing_app.request_changes.sql`](../db/changelog/marketing/views/marketing_app.request_changes.sql), [`marketing_app.request_status_history.sql`](../db/changelog/marketing/views/marketing_app.request_status_history.sql), [`marketing_app.requests.sql`](../db/changelog/marketing/views/marketing_app.requests.sql)
- Functions: [`marketing.check_request.sql`](../db/changelog/marketing/functions/marketing.check_request.sql), [`marketing.clean_text.sql`](../db/changelog/marketing/functions/marketing.clean_text.sql), [`marketing.request_lock.sql`](../db/changelog/marketing/functions/marketing.request_lock.sql), [`marketing.today.sql`](../db/changelog/marketing/functions/marketing.today.sql), [`marketing_app.requests_count.sql`](../db/changelog/marketing/functions/marketing_app.requests_count.sql)
- Triggers: [`marketing.requests_log.sql`](../db/changelog/marketing/triggers/marketing.requests_log.sql)

</details>

Commit: `9c22a82`

## 26. The history of everything for the administrator

An administrator sees each change in every area, all that was changed together with it, and the whole history of one record. Nothing can be
changed there. Without the permission the database shows no rows.

**Added files:**

- Schemas:
  - [`20261231-03-create-audit-app.sql`](../db/changelog/schemas/20261231-03-create-audit-app.sql): the public part of the history
- Tables:
  - [`20261231-03-add-audit-permission.sql`](../db/changelog/auth/tables/20261231-03-add-audit-permission.sql): the administrator may see the history of everything
- Views: [`audit_app.changes.sql`](../db/changelog/audit/views/audit_app.changes.sql), [`audit_app.people.sql`](../db/changelog/audit/views/audit_app.people.sql)
- Functions: [`audit_app.changes_count.sql`](../db/changelog/audit/functions/audit_app.changes_count.sql), [`audit_app.operation.sql`](../db/changelog/audit/functions/audit_app.operation.sql)

Commit: `03a722f`

## The areas

Steps 5, 12 and 17 are not here, because they changed many files and nothing in what the areas hold.

| Area | What it holds | Steps |
|---|---|---|
| `auth` | people, roles, permissions, sessions, and pictures of people | 1, 2, 3, 4, 11, 14, 23, 25, 26 |
| `audit` | the history of changes in all areas | 1, 2, 26 |
| `crm` | companies, leads, activities, offers, and what people in sales have done | 1, 3, 6, 7, 8, 9, 10, 14, 18, 20, 21, 22, 23, 24 |
| `delivery` | projects, services, renewals and charges | 1, 10, 13, 14 |
| `billing` | copies of clients and charges, invoices, corrections and payments | 14, 15, 16 |
| `jobs` | tasks done in the background, with each attempt | 19, 21, 22, 23 |
| `marketing` | requests for campaigns and posts | 25 |
