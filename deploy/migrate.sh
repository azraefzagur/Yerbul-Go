#!/usr/bin/env bash
# Applies database/NNN_*.sql in order and records each one in
# dbo.__SchemaMigrations, so a migration runs exactly once per database.
#
#   005_seed_demo_businesses.sql is demo data and is skipped (README §1).
#   fix_*.sql and seed_*.sql are one-off repairs and are never run here.
#
# Environment:
#   DB_HOST                 SQL Server host (default: sqlserver)
#   DB_NAME                 database to create/upgrade (default: YerbulDB)
#   DB_USER / DB_PASSWORD   SQL login with rights to create the database
#   DB_COLLATION            collation for a NEW database (default: Turkish_CI_AS,
#                           as the seed scripts contain Turkish text)
#   MIGRATIONS_DIR          default: /migrations
#   MIGRATIONS_BASELINE     e.g. 025 — for a database that was set up by
#                           hand: marks 001..025 as applied WITHOUT running
#                           them. Only used when the tracking table is empty.
set -euo pipefail

DB_HOST="${DB_HOST:-sqlserver}"
DB_NAME="${DB_NAME:-YerbulDB}"
DB_USER="${DB_USER:-sa}"
MIGRATIONS_DIR="${MIGRATIONS_DIR:-/migrations}"
DB_COLLATION="${DB_COLLATION:-Turkish_CI_AS}"
: "${DB_PASSWORD:?DB_PASSWORD is required}"

if [[ ! "$DB_COLLATION" =~ ^[A-Za-z0-9_]+$ ]]; then
  echo "DB_COLLATION may only contain letters, digits and underscores." >&2
  exit 1
fi
if [[ ! "$DB_NAME" =~ ^[A-Za-z0-9_]+$ ]]; then
  echo "DB_NAME may only contain letters, digits and underscores." >&2
  exit 1
fi

SQLCMD=/opt/mssql-tools18/bin/sqlcmd
# -C: trust the server certificate (container-internal traffic)
# -I: QUOTED_IDENTIFIER ON, -b: stop on error, -f 65001: read files as UTF-8
run() { "$SQLCMD" -S "$DB_HOST" -U "$DB_USER" -P "$DB_PASSWORD" -C -I -b -f 65001 "$@"; }

echo "Waiting for SQL Server at $DB_HOST..."
for attempt in $(seq 1 60); do
  if run -Q "SELECT 1" > /dev/null 2>&1; then break; fi
  if [[ "$attempt" == 60 ]]; then echo "SQL Server did not become available." >&2; exit 1; fi
  sleep 2
done

run -Q "IF DB_ID(N'$DB_NAME') IS NULL CREATE DATABASE [$DB_NAME] COLLATE $DB_COLLATION;"
run -d "$DB_NAME" -Q "
IF OBJECT_ID(N'dbo.__SchemaMigrations', N'U') IS NULL
    CREATE TABLE dbo.__SchemaMigrations (
        Name         NVARCHAR(200) NOT NULL CONSTRAINT PK___SchemaMigrations PRIMARY KEY,
        AppliedAtUtc DATETIME2(3)  NOT NULL CONSTRAINT DF___SchemaMigrations_AppliedAt DEFAULT SYSUTCDATETIME()
    );"

applied_count=$(run -d "$DB_NAME" -h -1 -W -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM dbo.__SchemaMigrations;" | tr -d '[:space:]')
has_users=$(run -d "$DB_NAME" -h -1 -W -Q "SET NOCOUNT ON; SELECT CASE WHEN OBJECT_ID(N'dbo.Users', N'U') IS NULL THEN 0 ELSE 1 END;" | tr -d '[:space:]')

if [[ "$applied_count" == "0" && "$has_users" == "1" ]]; then
  if [[ -z "${MIGRATIONS_BASELINE:-}" ]]; then
    echo "Database $DB_NAME already has tables but no migration history." >&2
    echo "Set MIGRATIONS_BASELINE to the last migration already applied (e.g. 025) and run again." >&2
    exit 1
  fi
  echo "Recording migrations up to ${MIGRATIONS_BASELINE} as already applied (baseline)."
  for file in "$MIGRATIONS_DIR"/[0-9][0-9][0-9]_*.sql; do
    name=$(basename "$file")
    [[ "${name:0:3}" > "$MIGRATIONS_BASELINE" ]] && continue
    run -d "$DB_NAME" -Q "SET NOCOUNT ON; INSERT INTO dbo.__SchemaMigrations (Name) VALUES (N'$name');"
  done
fi

for file in "$MIGRATIONS_DIR"/[0-9][0-9][0-9]_*.sql; do
  name=$(basename "$file")
  [[ "$name" == 005_* ]] && continue
  done_already=$(run -d "$DB_NAME" -h -1 -W -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM dbo.__SchemaMigrations WHERE Name = N'$name';" | tr -d '[:space:]')
  [[ "$done_already" != "0" ]] && continue
  if grep -qiE '^[[:space:]]*USE[[:space:]]' "$file"; then
    echo "$name contains a USE statement; refusing to run it." >&2
    exit 1
  fi
  echo "Applying $name"
  run -d "$DB_NAME" -i "$file" > /dev/null
  run -d "$DB_NAME" -Q "SET NOCOUNT ON; INSERT INTO dbo.__SchemaMigrations (Name) VALUES (N'$name');"
done

echo "Database $DB_NAME is up to date."
