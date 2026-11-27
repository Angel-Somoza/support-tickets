REVOKE ALL ON SCHEMA public FROM PUBLIC;
GRANT USAGE ON SCHEMA public TO tickets_api, reports_svc;

REVOKE ALL ON ALL TABLES    IN SCHEMA public FROM PUBLIC;
REVOKE ALL ON ALL SEQUENCES IN SCHEMA public FROM PUBLIC;

GRANT SELECT ON roles, statuses, status_transitions, Tickets,
                status_movements, audit TO tickets_api;
GRANT SELECT, INSERT, UPDATE ON users, repairman TO tickets_api;

GRANT SELECT ON roles, statuses, status_transitions, users, repairman,
                Tickets, status_movements, audit TO reports_svc;
GRANT INSERT, UPDATE ON Tickets TO reports_svc;
GRANT USAGE ON SEQUENCE tickets_ticket_id_seq TO reports_svc;