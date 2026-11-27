SET ROLE reports_svc;

CREATE VIEW VW_TICKET_DETAILS AS
SELECT t.ticket_id,
       t.ticket_number,
       t.title,
       t.description,
       t.created_at,
       t.closed_at,
       t.updated_at,
       t.status_id,
       e.name                                   AS status_name,
       t.requester_user_id,
       ur.full_name                             AS requester_name,
       ur.area                                  AS requester_area,
       t.technician_id,
       te.user_id                               AS technician_user_id,
       te.full_name                             AS technician_name,
       FN_DAYS_OPEN(t.created_at, t.closed_at)  AS days_open
FROM core.tickets t
JOIN core.statuses  e  ON e.status_id = t.status_id
JOIN core.users ur ON ur.user_id  = t.requester_user_id
LEFT JOIN core.repairman te ON te.technician_id = t.technician_id;

CREATE VIEW VW_PENDING_TICKETS AS
SELECT d.ticket_id,
       d.ticket_number,
       d.title,
       d.requester_name,
       d.technician_name,
       d.status_name,
       d.days_open
FROM VW_TICKET_DETAILS d
WHERE d.status_id IN (1, 2)
ORDER BY d.days_open DESC, d.ticket_number;

CREATE VIEW VW_TICKET_SUMMARY AS
SELECT e.status_id,
       e.name                                                     AS status_name,
       COUNT(t.ticket_id)                                         AS total_tickets,
       COALESCE(ROUND(AVG(FN_DAYS_OPEN(t.created_at, t.closed_at)), 1), 0) AS avg_days_open,
       COALESCE(string_agg(t.ticket_number, ', ' ORDER BY t.ticket_number), '') AS ticket_numbers
FROM core.statuses e
LEFT JOIN core.tickets t ON t.status_id = e.status_id
GROUP BY e.status_id, e.name
ORDER BY e.status_id;

CREATE VIEW VW_TICKET_HISTORY AS
SELECT m.movement_id,
       m.ticket_id,
       t.ticket_number,
       m.action,
       ps.name      AS previous_status,
       ns.name      AS new_status,
       pt.full_name AS previous_technician,
       nt.full_name AS new_technician,
       u.full_name  AS changed_by_name,
       m.changed_at
FROM core.status_movements m
JOIN core.tickets t ON t.ticket_id = m.ticket_id
LEFT JOIN core.statuses  ps ON ps.status_id = m.previous_status_id
LEFT JOIN core.statuses  ns ON ns.status_id = m.new_status_id
LEFT JOIN core.repairman pt ON pt.technician_id = m.previous_technician_id
LEFT JOIN core.repairman nt ON nt.technician_id = m.new_technician_id
LEFT JOIN core.users u  ON u.user_id = m.changed_by;

RESET ROLE;