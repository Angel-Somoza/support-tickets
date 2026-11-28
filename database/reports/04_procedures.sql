SET ROLE reports_svc;

CREATE PROCEDURE SP_CREATE_TICKET(
    p_title             varchar,
    p_description       text,
    p_requester_user_id integer,
    p_actor_user_id     integer,
    INOUT p_ticket_id     bigint  DEFAULT NULL,
    INOUT p_ticket_number varchar DEFAULT NULL
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog, public AS $$
DECLARE
    c_status_open     constant smallint := 1;
    c_role_admin      constant smallint := 1;
    c_role_requester  constant smallint := 3;
    v_role_id smallint;
    v_technician_id integer;
BEGIN
    SELECT a.o_role_id, a.o_technician_id
    INTO v_role_id, v_technician_id
    FROM fn_resolve_actor(p_actor_user_id) a;

    IF NOT (v_role_id = c_role_admin
            OR (v_role_id = c_role_requester AND p_actor_user_id = p_requester_user_id)) THEN
        RAISE EXCEPTION 'No tiene permiso para crear tickets a nombre de este usuario'
            USING ERRCODE = 'TK403';
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM core.users WHERE user_id = p_requester_user_id AND is_active
    ) THEN
        RAISE EXCEPTION 'El usuario solicitante no existe o esta inactivo'
            USING ERRCODE = 'TK404';
    END IF;

    INSERT INTO core.tickets (title, description, status_id, requester_user_id, modified_by)
    VALUES (btrim(p_title), btrim(p_description), c_status_open, p_requester_user_id, p_actor_user_id)
    RETURNING ticket_id, ticket_number INTO p_ticket_id, p_ticket_number;
END;
$$;

CREATE PROCEDURE SP_UPDATE_TICKET(
    p_ticket_id     bigint,
    p_title         varchar,
    p_description   text,
    p_actor_user_id integer
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog, public AS $$
DECLARE
    c_role_admin constant smallint := 1;
    v_role_id smallint;
    v_technician_id integer;
BEGIN
    SELECT a.o_role_id, a.o_technician_id
    INTO v_role_id, v_technician_id
    FROM fn_resolve_actor(p_actor_user_id) a;

    IF v_role_id <> c_role_admin THEN
        RAISE EXCEPTION 'Solo un Administrador puede editar tickets'
            USING ERRCODE = 'TK403';
    END IF;

    IF NOT EXISTS (SELECT 1 FROM core.tickets WHERE ticket_id = p_ticket_id) THEN
        RAISE EXCEPTION 'El ticket % no existe', p_ticket_id USING ERRCODE = 'TK404';
    END IF;

    UPDATE core.tickets
    SET title = btrim(p_title),
        description = btrim(p_description),
        modified_by = p_actor_user_id
    WHERE ticket_id = p_ticket_id;
END;
$$;

CREATE PROCEDURE SP_ASSIGN_TECHNICIAN(
    p_ticket_id     bigint,
    p_technician_id integer,
    p_actor_user_id integer
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog, public AS $$
DECLARE
    c_role_admin constant smallint := 1;
    v_role_id smallint;
    v_technician_id integer;
BEGIN
    SELECT a.o_role_id, a.o_technician_id
    INTO v_role_id, v_technician_id
    FROM fn_resolve_actor(p_actor_user_id) a;

    IF v_role_id <> c_role_admin THEN
        RAISE EXCEPTION 'Solo un Administrador puede asignar tecnicos'
            USING ERRCODE = 'TK403';
    END IF;

    IF NOT EXISTS (SELECT 1 FROM core.tickets WHERE ticket_id = p_ticket_id) THEN
        RAISE EXCEPTION 'El ticket % no existe', p_ticket_id USING ERRCODE = 'TK404';
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM core.repairman WHERE technician_id = p_technician_id AND is_active
    ) THEN
        RAISE EXCEPTION 'El tecnico no existe o esta inactivo' USING ERRCODE = 'TK404';
    END IF;

    UPDATE core.tickets
    SET technician_id = p_technician_id,
        modified_by = p_actor_user_id
    WHERE ticket_id = p_ticket_id;
END;
$$;

CREATE PROCEDURE SP_CHANGE_STATUS(
    p_ticket_id     bigint,
    p_new_status_id smallint,
    p_actor_user_id integer
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog, public AS $$
DECLARE
    c_role_admin      constant smallint := 1;
    c_role_technician constant smallint := 2;
    v_role_id smallint;
    v_actor_technician_id integer;
    v_ticket_technician_id integer;
BEGIN
    SELECT a.o_role_id, a.o_technician_id
    INTO v_role_id, v_actor_technician_id
    FROM fn_resolve_actor(p_actor_user_id) a;

    IF NOT EXISTS (SELECT 1 FROM core.statuses WHERE status_id = p_new_status_id) THEN
        RAISE EXCEPTION 'El estado indicado no es valido' USING ERRCODE = 'TK422';
    END IF;

    SELECT technician_id INTO v_ticket_technician_id
    FROM core.tickets
    WHERE ticket_id = p_ticket_id;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'El ticket % no existe', p_ticket_id USING ERRCODE = 'TK404';
    END IF;

    IF NOT (v_role_id = c_role_admin
            OR (v_role_id = c_role_technician
                AND v_actor_technician_id IS NOT NULL
                AND v_ticket_technician_id IS NOT NULL
                AND v_actor_technician_id = v_ticket_technician_id)) THEN
        RAISE EXCEPTION 'No tiene permiso para cambiar el estado de este ticket'
            USING ERRCODE = 'TK403';
    END IF;

    UPDATE core.tickets
    SET status_id = p_new_status_id,
        modified_by = p_actor_user_id
    WHERE ticket_id = p_ticket_id;
END;
$$;

CREATE PROCEDURE SP_CLOSE_TICKET(
    p_ticket_id     bigint,
    p_actor_user_id integer
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog, public AS $$
DECLARE
    c_status_closed constant smallint := 4;
BEGIN
    CALL SP_CHANGE_STATUS(p_ticket_id, c_status_closed, p_actor_user_id);
END;
$$;

RESET ROLE;