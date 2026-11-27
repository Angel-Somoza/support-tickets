INSERT INTO roles (role_id, name, description) VALUES
    (1, 'Administrador', 'Acceso total: usuarios, tecnicos, asignacion y cambio de estados'),
    (2, 'Tecnico',       'Acceso restringido: consulta sus tickets asignados, actualiza estado y cierra'),
    (3, 'Solicitante',   'Persona que reporta incidentes; puede crear tickets propios');

INSERT INTO statuses (status_id, name) VALUES
    (1, 'Abierto'),
    (2, 'En Proceso'),
    (3, 'Resuelto'),
    (4, 'Cerrado');

INSERT INTO status_transitions (from_status_id, to_status_id) VALUES
    (1, 2),
    (2, 3),
    (3, 2),
    (3, 4);