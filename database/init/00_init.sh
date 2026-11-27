#!/bin/sh
(
  set -eu

  : "${POSTGRES_USER:=postgres}"
  : "${API_DB_PASSWORD:?Missing variable API_DB_PASSWORD}"
  : "${REPORTS_SVC_PASSWORD:?Missing variable REPORTS_SVC_PASSWORD}"
  : "${DB_TIMEZONE:=America/Guatemala}"
  : "${LOAD_DEMO_DATA:=true}"
  : "${SQL_DIR:=$(cd "$(dirname "$0")/.." && pwd)}"

  export PGOPTIONS='--client-min-messages=warning'

  if [ -z "${CORE_HOST:-}" ]; then
    CORE_HOST=$(psql --no-psqlrc -qAt --username "$POSTGRES_USER" --dbname postgres \
      -c "SHOW unix_socket_directories" | cut -d, -f1 | tr -d ' ')
  fi
  if [ -z "${CORE_PORT:-}" ]; then
    CORE_PORT=$(psql --no-psqlrc -qAt --username "$POSTGRES_USER" --dbname postgres -c "SHOW port")
  fi

  export API_DB_PASSWORD REPORTS_SVC_PASSWORD DB_TIMEZONE CORE_HOST CORE_PORT

  run_sql() {
    echo "[init] $1 <- $2"
    psql -v ON_ERROR_STOP=1 --no-psqlrc -q --username "$POSTGRES_USER" \
      --dbname "$1" --file "$SQL_DIR/$2"
  }

  run_sql postgres cluster/00_roles_and_databases.sql

  run_sql bd_core_tickets core/01_schema.sql
  run_sql bd_core_tickets core/02_functions_triggers.sql
  run_sql bd_core_tickets core/03_catalogs.sql
  run_sql bd_core_tickets core/04_permissions.sql

  run_sql bd_reportes_tickets reports/01_fdw.sql
  run_sql bd_reportes_tickets reports/02_functions.sql
  run_sql bd_reportes_tickets reports/03_views.sql
  run_sql bd_reportes_tickets reports/04_procedures.sql
  run_sql bd_reportes_tickets reports/05_permissions.sql

  if [ "$LOAD_DEMO_DATA" = "true" ]; then
    run_sql bd_core_tickets demo/01_demo_core.sql
  fi

  echo "[init] Databases ready."
)