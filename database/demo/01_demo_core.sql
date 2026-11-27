CREATE EXTENSION IF NOT EXISTS pgcrypto;

INSERT INTO users (code, full_name, email, area, role_id, password_hash) VALUES
    ('A1', 'Administrador Demo', 'admin@gmail.com',    'Tecnologia', 1,
        crypt('Admin#Demo2026',   gen_salt('bf', 12))),
    ('T1', 'Tecnico Uno',        'tecnico1@gmail.com', 'Tecnologia', 2,
        crypt('Tecnico#Demo2026', gen_salt('bf', 12))),
    ('T2', 'Tecnico Dos',        'tecnico2@gmail.com', 'Tecnologia', 2,
        crypt('Tecnico#Demo2026', gen_salt('bf', 12)));

INSERT INTO users (code, full_name, email, area, role_id, password_hash) VALUES
    ('U1', 'Maria Lopez',  'maria.lopez@gmail.com',  'Contabilidad',     3,
        crypt('Solicitante#Demo2026', gen_salt('bf', 12))),
    ('U2', 'Jose Perez',   'jose.perez@gmail.com',   'Recursos Humanos', 3,
        crypt('Solicitante#Demo2026', gen_salt('bf', 12))),
    ('U3', 'Ana Garcia',   'ana.garcia@gmail.com',   'Ventas',           3,
        crypt('Solicitante#Demo2026', gen_salt('bf', 12)));

INSERT INTO users (code, full_name, email, area, role_id, password_hash) VALUES
    ('A2', 'Angel Somoza',   'angel.somoza@gmail.com',   'Tecnologia', 1,
        crypt('Admin#Demo2026',   gen_salt('bf', 12))),
    ('A3', 'Cristian Toj',   'cristian.toj@gmail.com',   'Tecnologia', 1,
        crypt('Admin#Demo2026',   gen_salt('bf', 12))),
    ('T3', 'Axel Avila',     'axel.avila@gmail.com',     'Tecnologia', 2,
        crypt('Tecnico#Demo2026', gen_salt('bf', 12))),
    ('T4', 'Edward Ruano',   'edward.ruano@gmail.com',   'Tecnologia', 2,
        crypt('Tecnico#Demo2026', gen_salt('bf', 12))),
    ('U4', 'Carlos Mendez',  'carlos.mendez@gmail.com',  'Compras',    3,
        crypt('Solicitante#Demo2026', gen_salt('bf', 12))),
    ('U5', 'Lucia Ramirez',  'lucia.ramirez@gmail.com',  'Logistica',  3,
        crypt('Solicitante#Demo2026', gen_salt('bf', 12)));

INSERT INTO repairman (code, full_name, specialty, email, user_id)
SELECT 'T1', 'Tecnico Uno', 'Redes', 'tecnico1@gmail.com', user_id
FROM users WHERE email = 'tecnico1@gmail.com';

INSERT INTO repairman (code, full_name, specialty, email, user_id)
SELECT 'T2', 'Tecnico Dos', 'Soporte de escritorio', 'tecnico2@gmail.com', user_id
FROM users WHERE email = 'tecnico2@gmail.com';

INSERT INTO repairman (code, full_name, specialty, email, user_id)
SELECT 'T3', 'Axel Avila', 'Redes', 'axel.avila@gmail.com', user_id
FROM users WHERE email = 'axel.avila@gmail.com';

INSERT INTO repairman (code, full_name, specialty, email, user_id)
SELECT 'T4', 'Edward Ruano', 'Soporte de escritorio', 'edward.ruano@gmail.com', user_id
FROM users WHERE email = 'edward.ruano@gmail.com';

INSERT INTO Tickets (title, description, requester_user_id, created_at, modified_by)
SELECT t.title, t.description, u.user_id, now() - t.age, adm.user_id
FROM (VALUES
    ('No hay internet en contabilidad', 'Desde la mañana nadie del area puede abrir paginas web.',        'maria.lopez@gmail.com', interval '6 days'),
    ('Impresora sin tinta',             'La impresora del segundo nivel no imprime en color.',            'jose.perez@gmail.com',  interval '4 days'),
    ('Solicitud de acceso al CRM',      'Necesito acceso al sistema CRM para el equipo de ventas nuevo.', 'ana.garcia@gmail.com',   interval '3 days'),
    ('Correo no sincroniza en celular', 'El correo corporativo dejo de sincronizar en mi telefono.',      'maria.lopez@gmail.com', interval '2 days'),
    ('Cambio de monitor',               'El monitor no funciona.',       'jose.perez@gmail.com',  interval '1 day')
) AS t(title, description, requester_email, age)
JOIN users u   ON u.email = t.requester_email
CROSS JOIN (SELECT user_id FROM users WHERE email = 'admin@gmail.com') adm
ORDER BY t.age DESC;


UPDATE Tickets SET technician_id = (SELECT technician_id FROM repairman WHERE code = 'T2'),
                   modified_by = (SELECT user_id FROM users WHERE email = 'admin@gmail.com')
WHERE title = 'Impresora sin tinta';


UPDATE Tickets SET technician_id = (SELECT technician_id FROM repairman WHERE code = 'T1'),
                   modified_by = (SELECT user_id FROM users WHERE email = 'admin@gmail.com')
WHERE title = 'No hay internet en contabilidad';
UPDATE Tickets SET status_id = 2,
                   modified_by = (SELECT user_id FROM users WHERE email = 'tecnico1@gmail.com')
WHERE title = 'No hay internet en contabilidad';


UPDATE Tickets SET technician_id = (SELECT technician_id FROM repairman WHERE code = 'T1'),
                   modified_by = (SELECT user_id FROM users WHERE email = 'admin@gmail.com')
WHERE title = 'Solicitud de acceso al CRM';
UPDATE Tickets SET status_id = 2,
                   modified_by = (SELECT user_id FROM users WHERE email = 'tecnico1@gmail.com')
WHERE title = 'Solicitud de acceso al CRM';
UPDATE Tickets SET status_id = 3,
                   modified_by = (SELECT user_id FROM users WHERE email = 'tecnico1@gmail.com')
WHERE title = 'Solicitud de acceso al CRM';


UPDATE Tickets SET technician_id = (SELECT technician_id FROM repairman WHERE code = 'T2'),
                   modified_by = (SELECT user_id FROM users WHERE email = 'admin@gmail.com')
WHERE title = 'Correo no sincroniza en celular';
UPDATE Tickets SET status_id = 2,
                   modified_by = (SELECT user_id FROM users WHERE email = 'tecnico2@gmail.com')
WHERE title = 'Correo no sincroniza en celular';
UPDATE Tickets SET status_id = 3,
                   modified_by = (SELECT user_id FROM users WHERE email = 'tecnico2@gmail.com')
WHERE title = 'Correo no sincroniza en celular';
UPDATE Tickets SET status_id = 4,
                   modified_by = (SELECT user_id FROM users WHERE email = 'tecnico2@gmail.com')
WHERE title = 'Correo no sincroniza en celular';

