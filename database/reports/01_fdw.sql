\getenv core_host CORE_HOST
\getenv core_port CORE_PORT
\getenv svc_password REPORTS_SVC_PASSWORD

CREATE EXTENSION IF NOT EXISTS postgres_fdw;

CREATE SERVER core_server
    FOREIGN DATA WRAPPER postgres_fdw
    OPTIONS (host :'core_host', port :'core_port', dbname 'bd_core_tickets');

GRANT USAGE ON FOREIGN SERVER core_server TO reports_svc;

CREATE USER MAPPING FOR reports_svc
    SERVER core_server
    OPTIONS (user 'reports_svc', password :'svc_password', password_required 'false');

GRANT USAGE, CREATE ON SCHEMA public TO reports_svc;

SET ROLE reports_svc;

CREATE SCHEMA core;
IMPORT FOREIGN SCHEMA public
    FROM SERVER core_server
    INTO core
    OPTIONS (import_not_null 'false');

RESET ROLE;