CREATE FUNCTION fn_set_updated_at() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
    NEW.updated_at := now();
    RETURN NEW;
END;
$$;

CREATE TRIGGER TR_USERS_UPDATED_AT BEFORE UPDATE ON users
    FOR EACH ROW EXECUTE FUNCTION fn_set_updated_at();
CREATE TRIGGER TR_REPAIRMAN_UPDATED_AT BEFORE UPDATE ON repairman
    FOR EACH ROW EXECUTE FUNCTION fn_set_updated_at();

CREATE FUNCTION fn_validate_technician_user() RETURNS trigger
LANGUAGE plpgsql SET search_path = pg_catalog, public AS $$
DECLARE
    c_role_technician constant smallint := 2;
    v_role_id smallint;
BEGIN
    IF NEW.user_id IS NOT NULL THEN
        SELECT role_id INTO v_role_id
        FROM users
        WHERE user_id = NEW.user_id;

        IF v_role_id IS DISTINCT FROM c_role_technician THEN
            RAISE EXCEPTION 'El usuario enlazado a un tecnico debe tener el rol Tecnico'
                USING ERRCODE = 'TK422';
        END IF;
    END IF;
    RETURN NEW;
END;
$$;

CREATE TRIGGER TR_REPAIRMAN_VALIDATE_USER BEFORE INSERT OR UPDATE OF user_id ON repairman
    FOR EACH ROW EXECUTE FUNCTION fn_validate_technician_user();

CREATE FUNCTION fn_tickets_before_insert() RETURNS trigger
LANGUAGE plpgsql SET search_path = pg_catalog, public AS $$
DECLARE
    c_status_open constant smallint := 1;
BEGIN
    IF NEW.ticket_id IS NULL THEN
        NEW.ticket_id := nextval(pg_get_serial_sequence('tickets', 'ticket_id'));
    END IF;

    NEW.created_at := COALESCE(NEW.created_at, now());
    NEW.updated_at := now();
    NEW.status_id  := COALESCE(NEW.status_id, c_status_open);
    NEW.ticket_number := COALESCE(
        NEW.ticket_number,
        'TCK-' || to_char(NEW.created_at, 'YYYY') || '-' || lpad(NEW.ticket_id::text, 6, '0')
    );

    IF NEW.status_id <> c_status_open THEN
        RAISE EXCEPTION 'Todo ticket nuevo debe iniciar en estado Abierto'
            USING ERRCODE = 'TK422';
    END IF;

    RETURN NEW;
END;
$$;

CREATE TRIGGER TR_TICKETS_BEFORE_INSERT BEFORE INSERT ON Tickets
    FOR EACH ROW EXECUTE FUNCTION fn_tickets_before_insert();

CREATE FUNCTION fn_tickets_before_update() RETURNS trigger
LANGUAGE plpgsql SET search_path = pg_catalog, public AS $$
DECLARE
    c_status_closed constant smallint := 4;
    c_role_admin    constant smallint := 1;
    v_old_name varchar(30);
    v_new_name varchar(30);
    v_admin_override boolean;
BEGIN
    IF NEW.ticket_id <> OLD.ticket_id
       OR NEW.ticket_number <> OLD.ticket_number
       OR NEW.created_at <> OLD.created_at THEN
        RAISE EXCEPTION 'Los campos ticket_id, ticket_number y created_at no se pueden modificar'
            USING ERRCODE = 'TK422';
    END IF;

    v_admin_override := NEW.status_id <> OLD.status_id
        AND EXISTS (
            SELECT 1
            FROM users
            WHERE user_id = NEW.modified_by
              AND role_id = c_role_admin
              AND is_active
        );

    IF OLD.status_id = c_status_closed AND NOT v_admin_override THEN
        RAISE EXCEPTION 'El ticket % esta cerrado y ya no se puede modificar', OLD.ticket_number
            USING ERRCODE = 'TK422';
    END IF;

    IF NEW.status_id <> OLD.status_id AND NOT v_admin_override THEN
        IF NOT EXISTS (
            SELECT 1
            FROM status_transitions
            WHERE from_status_id = OLD.status_id
              AND to_status_id   = NEW.status_id
        ) THEN
            SELECT name INTO v_old_name FROM statuses WHERE status_id = OLD.status_id;
            SELECT name INTO v_new_name FROM statuses WHERE status_id = NEW.status_id;
            RAISE EXCEPTION 'Transicion de estado no permitida: % -> %', v_old_name, v_new_name
                USING ERRCODE = 'TK422';
        END IF;
    END IF;

    NEW.closed_at  := CASE WHEN NEW.status_id = c_status_closed THEN now() ELSE NULL END;
    NEW.updated_at := now();
    RETURN NEW;
END;
$$;

CREATE TRIGGER TR_TICKETS_BEFORE_UPDATE BEFORE UPDATE ON Tickets
    FOR EACH ROW EXECUTE FUNCTION fn_tickets_before_update();

CREATE FUNCTION fn_log_movements() RETURNS trigger
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog, public AS $$
BEGIN
    IF TG_OP = 'INSERT' THEN
        INSERT INTO status_movements
            (ticket_id, action, new_status_id, new_technician_id, changed_by)
        VALUES
            (NEW.ticket_id, 'CREATED', NEW.status_id, NEW.technician_id, NEW.modified_by);
        RETURN NULL;
    END IF;

    IF NEW.status_id <> OLD.status_id THEN
        INSERT INTO status_movements
            (ticket_id, action, previous_status_id, new_status_id, changed_by)
        VALUES
            (NEW.ticket_id, 'STATUS_CHANGED', OLD.status_id, NEW.status_id, NEW.modified_by);
    END IF;

    IF NEW.technician_id IS DISTINCT FROM OLD.technician_id THEN
        INSERT INTO status_movements
            (ticket_id, action, previous_technician_id, new_technician_id, changed_by)
        VALUES
            (NEW.ticket_id, 'ASSIGNED', OLD.technician_id, NEW.technician_id, NEW.modified_by);
    END IF;

    IF NEW.title <> OLD.title OR NEW.description <> OLD.description THEN
        INSERT INTO status_movements
            (ticket_id, action, changed_by)
        VALUES
            (NEW.ticket_id, 'EDITED', NEW.modified_by);
    END IF;

    RETURN NULL;
END;
$$;

CREATE TRIGGER TR_LOG_MOVEMENTS AFTER INSERT OR UPDATE ON Tickets
    FOR EACH ROW EXECUTE FUNCTION fn_log_movements();

CREATE FUNCTION fn_audit_row() RETURNS trigger
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog, public AS $$
DECLARE
    c_volatile constant text[] := ARRAY['updated_at', 'failed_login_attempts', 'locked_until'];
    v_old      jsonb;
    v_new      jsonb;
    v_old_diff jsonb;
    v_new_diff jsonb;
    v_actor    integer;
BEGIN
    v_actor := (COALESCE(to_jsonb(NEW), to_jsonb(OLD)) ->> 'modified_by')::integer;

    IF TG_OP IN ('UPDATE', 'DELETE') THEN
        v_old := to_jsonb(OLD) - 'password_hash';
    END IF;
    IF TG_OP IN ('INSERT', 'UPDATE') THEN
        v_new := to_jsonb(NEW) - 'password_hash';
    END IF;

    IF TG_OP = 'UPDATE' THEN
        IF (to_jsonb(OLD) ->> 'password_hash') IS DISTINCT FROM (to_jsonb(NEW) ->> 'password_hash') THEN
            v_new := v_new || jsonb_build_object('password_changed', true);
        END IF;

        SELECT jsonb_object_agg(n.key, n.value),
               jsonb_object_agg(n.key, COALESCE(v_old -> n.key, 'null'::jsonb))
        INTO v_new_diff, v_old_diff
        FROM jsonb_each(v_new) AS n
        WHERE (v_old -> n.key) IS DISTINCT FROM n.value
          AND n.key <> ALL (c_volatile);

        IF v_new_diff IS NULL THEN
            RETURN NULL;
        END IF;
        v_old := v_old_diff;
        v_new := v_new_diff;
    END IF;

    INSERT INTO audit (changed_by, action, table_name, record_id, old_values, new_values)
    VALUES (
        v_actor,
        TG_OP,
        TG_TABLE_NAME,
        COALESCE(to_jsonb(NEW), to_jsonb(OLD)) ->> TG_ARGV[0],
        v_old,
        v_new
    );
    RETURN NULL;
END;
$$;

CREATE TRIGGER TR_AUDIT_USERS AFTER INSERT OR UPDATE OR DELETE ON users
    FOR EACH ROW EXECUTE FUNCTION fn_audit_row('user_id');
CREATE TRIGGER TR_AUDIT_REPAIRMAN AFTER INSERT OR UPDATE OR DELETE ON repairman
    FOR EACH ROW EXECUTE FUNCTION fn_audit_row('technician_id');
CREATE TRIGGER TR_AUDIT_TICKETS AFTER INSERT OR UPDATE OR DELETE ON Tickets
    FOR EACH ROW EXECUTE FUNCTION fn_audit_row('ticket_id');

CREATE FUNCTION fn_prevent_log_changes() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
    RAISE EXCEPTION 'Las bitacoras son de solo lectura: no se pueden modificar ni eliminar registros'
        USING ERRCODE = 'TK403';
END;
$$;

CREATE TRIGGER TR_STATUS_MOVEMENTS_IMMUTABLE BEFORE UPDATE OR DELETE ON status_movements
    FOR EACH ROW EXECUTE FUNCTION fn_prevent_log_changes();
CREATE TRIGGER TR_AUDIT_IMMUTABLE BEFORE UPDATE OR DELETE ON audit
    FOR EACH ROW EXECUTE FUNCTION fn_prevent_log_changes();