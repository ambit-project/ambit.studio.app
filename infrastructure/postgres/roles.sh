#!/usr/bin/env bash
# Creates the database and its roles, or updates them when they exist. Never deletes data.
# Expects PGHOST, PGUSER and PGPASSWORD of a superuser, DB_NAME and the passwords below.
set -euo pipefail

: "${DB_NAME:?}" "${DB_MIGRATOR_PASSWORD:?}" "${DB_APP_PASSWORD:?}"

psql --no-psqlrc --quiet --dbname postgres \
    --set ON_ERROR_STOP=1 \
    --set db_name="$DB_NAME" \
    --set migrator_password="$DB_MIGRATOR_PASSWORD" \
    --set app_password="$DB_APP_PASSWORD" <<'SQL'
select format('create role %I', name)
from unnest(array['app_owner', 'app_migrator', 'app']) name
where not exists (select from pg_roles where rolname = name)
\gexec

-- The owner of everything. Views and procedures run with its rights, so row-level security must apply to it too.
alter role app_owner nologin nosuperuser nocreatedb nocreaterole nobypassrls;
-- Also makes and restores backups, in Portabase. A backup needs all rows, and without bypassrls pg_dump refuses a table with a policy.
-- It can already act as the owner of the policies, so this opens nothing new.
alter role app_migrator login nosuperuser nocreatedb nocreaterole bypassrls password :'migrator_password';
-- The gateway and the services.
alter role app login nosuperuser nocreatedb nocreaterole nobypassrls password :'app_password';

-- Only the migrations may act as the owner.
grant app_owner to app_migrator;
-- Portabase ends the other connections to the database before it restores a backup.
grant pg_signal_backend, pg_signal_autovacuum_worker to app_migrator;

-- Limits belong to the role, so no connection can forget them.
alter role app set statement_timeout = '10s';
alter role app set lock_timeout = '2s';
alter role app set idle_in_transaction_session_timeout = '10s';

select format('create database %I owner app_migrator', :'db_name')
where not exists (select from pg_database where datname = :'db_name')
\gexec

-- Without this every role could also connect to the databases of the server and create temporary tables there.
revoke all on database postgres, template1 from public;
revoke all on database :"db_name" from public;
grant connect on database :"db_name" to app;

\connect :"db_name"
revoke all on schema public from public;
SQL

echo "Database $DB_NAME and its roles are ready."
