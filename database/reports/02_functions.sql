SET ROLE reports_svc;

ALTER DEFAULT PRIVILEGES FOR ROLE reports_svc IN SCHEMA public
    REVOKE EXECUTE ON ROUTINES FROM PUBLIC;

CREATE FUNCTION FN_DAYS_OPEN(p_created_at timestamptz, p_closed_at timestamptz DEFAULT NULL)
RETURNS integer
LANGUAGE sql STABLE PARALLEL SAFE AS $$
    SELECT GREATEST(0, COALESCE(p_closed_at, now())::date - p_created_at::date);
$$;

CREATE FUNCTION FN_DAYS_OPEN(p_ticket_id bigint)
RETURNS integer
LANGUAGE sql STABLE SECURITY DEFINER SET search_path = pg_catalog, public AS $$
    SELECT FN_DAYS_OPEN(t.created_at, t.closed_at)
    FROM core.tickets t
    WHERE t.ticket_id = p_ticket_id;
$$;

CREATE FUNCTION fn_resolve_actor(
    p_actor_user_id integer,
    OUT o_role_id smallint,
    OUT o_technician_id integer
)
LANGUAGE plpgsql STABLE SECURITY DEFINER SET search_path = pg_catalog, public AS $$
BEGIN
    SELECT u.role_id, te.technician_id
    INTO o_role_id, o_technician_id
    FROM core.users u
    LEFT JOIN core.repairman te ON te.user_id = u.user_id AND te.is_active
    WHERE u.user_id = p_actor_user_id
      AND u.is_active;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'El usuario que realiza la accion no existe o esta inactivo'
            USING ERRCODE = 'TK403';
    END IF;
END;
$$;

RESET ROLE;