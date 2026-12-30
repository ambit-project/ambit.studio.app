#!/usr/bin/env bash
# Creates the database and its roles, or updates them when they exist. Never deletes data.
# Expects PGHOST, PGUSER and PGPASSWORD of a superuser, DB_NAME and the passwords below.
set -euo pipefail

: "${DB_NAME:?}" "${DB_MIGRATOR_PASSWORD:?}" "${DB_GATEWAY_PASSWORD:?}" "${DB_CRM_PASSWORD:?}" "${DB_DELIVERY_PASSWORD:?}" "${DB_BILLING_PASSWORD:?}"

psql --no-psqlrc --quiet --dbname postgres \
    --set ON_ERROR_STOP=1 \
    --set db_name="$DB_NAME" \
    --set migrator_password="$DB_MIGRATOR_PASSWORD" \
    --set gateway_password="$DB_GATEWAY_PASSWORD" \
    --set crm_password="$DB_CRM_PASSWORD" \
    --set delivery_password="$DB_DELIVERY_PASSWORD" \
    --set billing_password="$DB_BILLING_PASSWORD" <<'SQL'
select format('create role %I', name)
from unnest(array['auth_owner', 'audit_owner', 'crm_owner', 'delivery_owner', 'billing_owner',
                  'studio_migrator', 'studio_gateway', 'studio_crm', 'studio_delivery', 'studio_billing']) name
where not exists (select from pg_roles where rolname = name)
\gexec

-- Owners of schemas. Views and procedures run with their rights, so row-level security must apply to them too.
select format('alter role %I nologin nosuperuser nocreatedb nocreaterole nobypassrls', name)
from unnest(array['auth_owner', 'audit_owner', 'crm_owner', 'delivery_owner', 'billing_owner']) name
\gexec

alter role studio_migrator login nosuperuser nocreatedb nocreaterole nobypassrls password :'migrator_password';
alter role studio_gateway login nosuperuser nocreatedb nocreaterole nobypassrls password :'gateway_password';
alter role studio_crm login nosuperuser nocreatedb nocreaterole nobypassrls password :'crm_password';
alter role studio_delivery login nosuperuser nocreatedb nocreaterole nobypassrls password :'delivery_password';
alter role studio_billing login nosuperuser nocreatedb nocreaterole nobypassrls password :'billing_password';

-- Only the migrations may act as the owners.
grant auth_owner, audit_owner, crm_owner, delivery_owner, billing_owner to studio_migrator;

-- Limits belong to the role, so no connection can forget them.
select format('alter role %I set %s', name, setting)
from unnest(array['studio_gateway', 'studio_crm', 'studio_delivery', 'studio_billing']) name,
     unnest(array['statement_timeout = ''10s''', 'lock_timeout = ''2s''',
                  'idle_in_transaction_session_timeout = ''10s''']) setting
\gexec

select format('create database %I owner studio_migrator', :'db_name')
where not exists (select from pg_database where datname = :'db_name')
\gexec

-- Without this every role could also connect to the databases of the server and create temporary tables there.
revoke all on database postgres, template1 from public;
revoke all on database :"db_name" from public;
grant connect on database :"db_name" to studio_gateway, studio_crm, studio_delivery, studio_billing;

\connect :"db_name"
revoke all on schema public from public;
SQL

echo "Database $DB_NAME and its roles are ready."
