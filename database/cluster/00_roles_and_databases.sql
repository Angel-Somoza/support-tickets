\getenv api_password API_DB_PASSWORD
\getenv svc_password REPORTS_SVC_PASSWORD
\getenv db_timezone DB_TIMEZONE

CREATE ROLE tickets_api LOGIN PASSWORD :'api_password'
    NOSUPERUSER NOCREATEDB NOCREATEROLE;

CREATE ROLE reports_svc LOGIN PASSWORD :'svc_password'
    NOSUPERUSER NOCREATEDB NOCREATEROLE;

CREATE DATABASE bd_core_tickets;
CREATE DATABASE bd_reportes_tickets;

ALTER DATABASE bd_core_tickets     SET timezone TO :'db_timezone';
ALTER DATABASE bd_reportes_tickets SET timezone TO :'db_timezone';

REVOKE ALL ON DATABASE bd_core_tickets     FROM PUBLIC;
REVOKE ALL ON DATABASE bd_reportes_tickets FROM PUBLIC;

GRANT CONNECT ON DATABASE bd_core_tickets     TO tickets_api, reports_svc;
GRANT CONNECT ON DATABASE bd_reportes_tickets TO tickets_api, reports_svc;

GRANT CREATE ON DATABASE bd_reportes_tickets TO reports_svc;