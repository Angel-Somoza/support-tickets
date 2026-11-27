
\set ON_ERROR_STOP on
\pset pager off
\pset tuples_only on
\pset format unaligned
\echo '=== Tests: BD_REPORTES_TICKETS ==='

CREATE FUNCTION pg_temp.assert(p_condition boolean, p_message text) RETURNS text
LANGUAGE plpgsql AS $$
BEGIN
    IF p_condition IS NOT TRUE THEN
        RAISE EXCEPTION 'FAIL: %', p_message;
    END IF;
    RETURN 'ok';
END;
$$;

-- Runs a statement and checks that it fails with the given SQLSTATE
CREATE PROCEDURE pg_temp.expect_error(p_sql text, p_sqlstate text)
LANGUAGE plpgsql AS $$
DECLARE
    v_raised boolean := false;
BEGIN
    BEGIN
        EXECUTE p_sql;
    EXCEPTION WHEN OTHERS THEN
        v_raised := true;
        IF SQLSTATE <> p_sqlstate THEN
            RAISE EXCEPTION 'FAIL: expected error % but got % (%). Statement: %',
                p_sqlstate, SQLSTATE, SQLERRM, p_sql;
        END IF;
    END;
    IF NOT v_raised THEN
        RAISE EXCEPTION 'FAIL: expected error % and none was raised. Statement: %', p_sqlstate, p_sql;
    END IF;
END;
$$;

-- Demo data ids (read as reports_svc, which can see core.*)
SET ROLE reports_svc;
SELECT user_id AS admin_id FROM core.users WHERE email = 'admin@gmail.com' \gset
SELECT user_id AS tech1_user FROM core.users WHERE email = 'tecnico1@gmail.com' \gset
SELECT user_id AS tech2_user FROM core.users WHERE email = 'tecnico2@gmail.com' \gset
SELECT user_id AS req1 FROM core.users WHERE email = 'maria.lopez@gmail.com' \gset
SELECT user_id AS req2 FROM core.users WHERE email = 'jose.perez@gmail.com' \gset
SELECT technician_id AS tech1 FROM core.repairman WHERE code = 'T1' \gset
SELECT technician_id AS tech2 FROM core.repairman WHERE code = 'T2' \gset
RESET ROLE;

-- Everything below runs as the API (tickets_api)
SET ROLE tickets_api;

\echo '1. Administrator creates a ticket (initial status open)'
CALL SP_CREATE_TICKET('Prueba de humo: sin acceso a VPN', 'No puedo conectarme a la VPN desde casa.', :req1, :admin_id, NULL, NULL) \gset new_
SELECT pg_temp.assert(:new_p_ticket_id IS NOT NULL, 'SP_CREATE_TICKET did not return the id');
SELECT pg_temp.assert(:'new_p_ticket_number' ~ '^TCK-[0-9]{4}-[0-9]{6}$', 'Invalid ticket number format');
SELECT pg_temp.assert(
    (SELECT status_name = 'Abierto' AND technician_id IS NULL AND days_open = 0
     FROM VW_TICKET_DETAILS WHERE ticket_id = :new_p_ticket_id),
    'New ticket must be open, unassigned and 0 days old');

\echo '2. Only an administrator (or the requester themselves) can create tickets'
CALL pg_temp.expect_error(
    format('CALL SP_CREATE_TICKET(%L, %L, %s, %s, NULL, NULL)', 'Ticket invalido', 'Un tecnico no deberia poder crearlo', :req1, :tech1_user), 'TK403');
CALL pg_temp.expect_error(
    format('CALL SP_CREATE_TICKET(%L, %L, %s, %s, NULL, NULL)', 'Ticket invalido', 'Un solicitante no crea tickets de otro', :req1, :req2), 'TK403');
CALL SP_CREATE_TICKET('Ticket propio del solicitante', 'El solicitante crea un ticket a su nombre.', :req2, :req2, NULL, NULL) \gset own_
SELECT pg_temp.assert(:own_p_ticket_id IS NOT NULL, 'Requester should be able to create their own ticket');

\echo '3. Data validation (title too short)'
CALL pg_temp.expect_error(
    format('CALL SP_CREATE_TICKET(%L, %L, %s, %s, NULL, NULL)', 'abc', 'Descripcion suficientemente larga', :req1, :admin_id), '23514');

\echo '4. Assign technician (administrator only)'
CALL pg_temp.expect_error(
    format('CALL SP_ASSIGN_TECHNICIAN(%s, %s, %s)', :new_p_ticket_id, :tech1, :tech1_user), 'TK403');
CALL SP_ASSIGN_TECHNICIAN(:new_p_ticket_id, :tech1, :admin_id);
SELECT pg_temp.assert(
    (SELECT technician_name = 'Tecnico Uno' FROM VW_TICKET_DETAILS WHERE ticket_id = :new_p_ticket_id),
    'Technician was not assigned');
CALL pg_temp.expect_error(
    format('CALL SP_ASSIGN_TECHNICIAN(999999, %s, %s)', :tech1, :admin_id), 'TK404');

\echo '5. Status change: technician permissions'
CALL pg_temp.expect_error(
    format('CALL SP_CHANGE_STATUS(%s, %s::smallint, %s)', :new_p_ticket_id, 2, :tech2_user), 'TK403');
CALL SP_CHANGE_STATUS(:new_p_ticket_id, 2::smallint, :tech1_user);
SELECT pg_temp.assert(
    (SELECT status_name = 'En Proceso' FROM VW_TICKET_DETAILS WHERE ticket_id = :new_p_ticket_id),
    'Status did not change to in progress');

\echo '6. Invalid transitions'
CALL pg_temp.expect_error(
    format('CALL SP_CHANGE_STATUS(%s, %s::smallint, %s)', :new_p_ticket_id, 4, :tech1_user), 'TK422');
CALL pg_temp.expect_error(
    format('CALL SP_CHANGE_STATUS(%s, %s::smallint, %s)', :new_p_ticket_id, 1, :tech1_user), 'TK422');
CALL pg_temp.expect_error(
    format('CALL SP_CHANGE_STATUS(%s, %s::smallint, %s)', :new_p_ticket_id, 99, :tech1_user), 'TK422');
CALL pg_temp.expect_error(
    format('CALL SP_CHANGE_STATUS(999999, %s::smallint, %s)', 3, :admin_id), 'TK404');

\echo '7. A ticket without technician cannot leave open status'
CALL pg_temp.expect_error(
    format('CALL SP_CHANGE_STATUS(%s, %s::smallint, %s)', :own_p_ticket_id, 2, :admin_id), '23514');

\echo '8. Resolve, edit and close'
CALL SP_CHANGE_STATUS(:new_p_ticket_id, 3::smallint, :tech1_user);
CALL pg_temp.expect_error(
    format('CALL SP_UPDATE_TICKET(%s, %L, %L, %s)', :new_p_ticket_id, 'Titulo editado por tecnico', 'Descripcion editada por tecnico', :tech1_user), 'TK403');
CALL SP_UPDATE_TICKET(:new_p_ticket_id, 'Prueba de humo: VPN sin acceso (editado)', 'Descripcion actualizada por el administrador.', :admin_id);
CALL SP_CLOSE_TICKET(:new_p_ticket_id, :tech1_user);
SELECT pg_temp.assert(
    (SELECT status_name = 'Cerrado' AND closed_at IS NOT NULL FROM VW_TICKET_DETAILS WHERE ticket_id = :new_p_ticket_id),
    'Ticket was not closed with a closing date');

\echo '9. A closed ticket cannot be modified'
CALL pg_temp.expect_error(
    format('CALL SP_UPDATE_TICKET(%s, %L, %L, %s)', :new_p_ticket_id, 'Titulo nuevo valido', 'Descripcion nueva valida', :admin_id), 'TK422');
CALL pg_temp.expect_error(
    format('CALL SP_ASSIGN_TECHNICIAN(%s, %s, %s)', :new_p_ticket_id, :tech2, :admin_id), 'TK422');
CALL pg_temp.expect_error(
    format('CALL SP_CHANGE_STATUS(%s, %s::smallint, %s)', :new_p_ticket_id, 2, :admin_id), 'TK422');

\echo '10. Attention history (TR_LOG_MOVEMENTS)'
SELECT pg_temp.assert(
    (SELECT string_agg(action, ',' ORDER BY movement_id)
     FROM VW_TICKET_HISTORY WHERE ticket_id = :new_p_ticket_id)
    = 'CREATED,ASSIGNED,STATUS_CHANGED,STATUS_CHANGED,EDITED,STATUS_CHANGED',
    'Unexpected history sequence');
SELECT pg_temp.assert(
    (SELECT previous_status = 'Resuelto' AND new_status = 'Cerrado' AND changed_by_name = 'Tecnico Uno'
     FROM VW_TICKET_HISTORY
     WHERE ticket_id = :new_p_ticket_id ORDER BY movement_id DESC LIMIT 1),
    'Last movement must record previous status, new status and user');

\echo '11. Views and days function'
SELECT pg_temp.assert(
    (SELECT count(*) = 4 FROM VW_TICKET_SUMMARY),
    'VW_TICKET_SUMMARY must show the 4 statuses');
SELECT pg_temp.assert(
    (SELECT sum(total_tickets) FROM VW_TICKET_SUMMARY) = (SELECT count(*) FROM VW_TICKET_DETAILS),
    'Summary does not match the ticket total');
SELECT pg_temp.assert(
    NOT EXISTS (SELECT 1 FROM VW_PENDING_TICKETS WHERE ticket_id = :new_p_ticket_id)
    AND EXISTS (SELECT 1 FROM VW_PENDING_TICKETS WHERE ticket_id = :own_p_ticket_id),
    'VW_PENDING_TICKETS must only include open and in progress');
SELECT pg_temp.assert(
    (SELECT days_open = 6 AND FN_DAYS_OPEN(ticket_id) = 6
     FROM VW_TICKET_DETAILS WHERE title = 'No hay internet en contabilidad'),
    'FN_DAYS_OPEN must return 6 days for the demo ticket');
SELECT pg_temp.assert(FN_DAYS_OPEN(now() - interval '10 days') = 10, 'FN_DAYS_OPEN(date) failed');
SELECT pg_temp.assert(FN_DAYS_OPEN(now() - interval '10 days', now() - interval '4 days') = 6,
    'FN_DAYS_OPEN with closing date failed');

\echo '12. The API cannot bypass the procedures (core schema and internal functions)'
CALL pg_temp.expect_error('SELECT * FROM core.tickets', '42501');
CALL pg_temp.expect_error('SELECT * FROM fn_resolve_actor(1)', '42501');

RESET ROLE;
\echo '=== BD_REPORTES_TICKETS: OK ==='

-- ----------------------------------------------------------------------------
\echo ''
\echo '=== Tests: BD_CORE_TICKETS ==='
\connect bd_core_tickets

CREATE FUNCTION pg_temp.assert(p_condition boolean, p_message text) RETURNS text
LANGUAGE plpgsql AS $$
BEGIN
    IF p_condition IS NOT TRUE THEN
        RAISE EXCEPTION 'FAIL: %', p_message;
    END IF;
    RETURN 'ok';
END;
$$;

CREATE PROCEDURE pg_temp.expect_error(p_sql text, p_sqlstate text)
LANGUAGE plpgsql AS $$
DECLARE
    v_raised boolean := false;
BEGIN
    BEGIN
        EXECUTE p_sql;
    EXCEPTION WHEN OTHERS THEN
        v_raised := true;
        IF SQLSTATE <> p_sqlstate THEN
            RAISE EXCEPTION 'FAIL: expected error % but got % (%). Statement: %',
                p_sqlstate, SQLSTATE, SQLERRM, p_sql;
        END IF;
    END;
    IF NOT v_raised THEN
        RAISE EXCEPTION 'FAIL: expected error % and none was raised. Statement: %', p_sqlstate, p_sql;
    END IF;
END;
$$;

\echo '13. Constraints on users and repairman tables'
SET ROLE tickets_api;
CALL pg_temp.expect_error(
    $$INSERT INTO users (code, full_name, email, area, role_id) VALUES ('U900', 'Persona Invalida', 'correo-sin-arroba', 'TI', 3)$$, '23514');
CALL pg_temp.expect_error(
    $$INSERT INTO users (code, full_name, email, area, role_id) VALUES ('U901', 'Correo Duplicado', 'ADMIN@gmail.com', 'TI', 3)$$, '23505');
CALL pg_temp.expect_error(
    $$INSERT INTO users (code, full_name, email, area, role_id) VALUES ('U902', 'Rol Inexistente', 'rol.malo@gmail.com', 'TI', 99)$$, '23503');
CALL pg_temp.expect_error(
    $$INSERT INTO users (code, full_name, email, area, role_id) VALUES ('A777', 'Codigo Con Rol Incorrecto', 'rol.codigo@gmail.com', 'TI', 2)$$, '23514');
CALL pg_temp.expect_error(
    $$INSERT INTO users (code, full_name, email, area, role_id) VALUES ('U012', 'Codigo Con Formato Invalido', 'formato.codigo@gmail.com', 'TI', 3)$$, '23514');
CALL pg_temp.expect_error(
    $$INSERT INTO repairman (code, full_name, specialty, email, user_id)
      SELECT 'T900', 'Enlace Invalido', 'Redes', 'enlace.malo@gmail.com', user_id FROM users WHERE email = 'maria.lopez@gmail.com'$$, 'TK422');

\echo '14. Audit: user insert and change (without exposing password_hash)'
INSERT INTO users (code, full_name, email, area, role_id, password_hash, modified_by)
SELECT 'U950', 'Usuario Auditado', 'auditado@gmail.com', 'Ventas', 3, 'hash-de-prueba', user_id
FROM users WHERE email = 'admin@gmail.com';
UPDATE users SET area = 'Mercadeo', password_hash = 'otro-hash',
       modified_by = (SELECT user_id FROM users WHERE email = 'admin@gmail.com')
WHERE code = 'U950';
-- Login counter changes alone must not generate audit rows
UPDATE users SET failed_login_attempts = 3 WHERE code = 'U950';
SELECT pg_temp.assert(
    (SELECT count(*) = 2 FROM audit
     WHERE table_name = 'users' AND record_id = (SELECT user_id::text FROM users WHERE code = 'U950')),
    'There must be exactly 2 audit rows (insert and change)');
SELECT pg_temp.assert(
    (SELECT old_values ->> 'area' = 'Ventas' AND new_values ->> 'area' = 'Mercadeo'
            AND (new_values ->> 'password_changed')::boolean
            AND NOT new_values ? 'password_hash' AND NOT old_values ? 'password_hash'
     FROM audit
     WHERE action = 'UPDATE' AND table_name = 'users'
       AND record_id = (SELECT user_id::text FROM users WHERE code = 'U950')),
    'Audit must store old and new values without password_hash');

\echo '15. The API cannot write tickets or logs directly'
CALL pg_temp.expect_error($$UPDATE Tickets SET title = 'Hackeado desde la API'$$, '42501');
CALL pg_temp.expect_error($$DELETE FROM status_movements$$, '42501');
CALL pg_temp.expect_error($$INSERT INTO audit (action, table_name, record_id) VALUES ('INSERT', 'x', '1')$$, '42501');
RESET ROLE;

\echo '16. Logs are immutable even for the owner'
CALL pg_temp.expect_error($$UPDATE status_movements SET action = 'EDITED'$$, 'TK403');
CALL pg_temp.expect_error($$DELETE FROM audit$$, 'TK403');

\echo '17. Ticket audit records technician and status changes'
SELECT pg_temp.assert(
    EXISTS (SELECT 1 FROM audit
            WHERE table_name = 'tickets' AND action = 'UPDATE' AND new_values ? 'technician_id'),
    'Technician assignment was not audited');
SELECT pg_temp.assert(
    EXISTS (SELECT 1 FROM audit
            WHERE table_name = 'tickets' AND action = 'UPDATE'
              AND new_values ->> 'status_id' = '4' AND old_values ->> 'status_id' = '3'),
    'Ticket closing was not audited');

\echo '=== BD_CORE_TICKETS: OK ==='
\echo ''
\echo 'ALL TESTS PASSED'