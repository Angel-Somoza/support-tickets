# sistema de gestion de tickets interno

## Docker - Data base
La base de datos esta costruida sobre un docker el cual tiene como nombre support_tickets_db para su facil instalacion y uso.
La imagen que usamos es  postgres:16-alpine, colocando los variables de entorno que estan en el `.env.example`, con un puerto 
determinado de postgres, lo volumenes que donde se almacenara y leera, con su test correspondiente antes de hacer el levantamiento.
Tenemos dos roles en la base de datos `tickets_api` el cual solo puede ver y editar users, repairman en la bd_core_tickets y en db_reportes_tickets solo ejecuta SPs y consultar las vistas(es la que usara el backend)
es el usuario remoto del enlace `postgres_fdw` entre las dos bases y el dueño de los SPs y vistas. En `bd_core_tickets` solo puede leer y escribir la tabla `Tickets`. No se usa para conectarse manualmente.
ahora si quieren ver todos usen el rol postgres y puede hacer lo que deseen.

# BD_CORE_TICKETS - base transancional 

`Tablas`  
Tenemos un total de 8 tablas las cuales son:
roles; son los roles del sistema
users: usuarios, con su codigo, rol y credenciales
repairman: tecnicos con su especialidad, vinculados al usuarios
statuses: Estados del ticket, abierto, en proceso, resuelto, cerrado
status_transitions: cambios de estado permitidos
tickets: tickets de soporte
status_movements: Historial de atencion de cada ticket
audit: Auditoria de cambios, con valores anteriores o nuevos


# Triggers
`TR_USERS_UPDATED_AT` actualiza la fecha de modificacion de un usuario 
`TR_REPAIRMAN_UPDATED_AT` actualiza la fecha de modificaicon de un tecnico
`TR_REPAIRMAN_VALIDATE_USER` valida que el usuario vinculado a un tecnivo tenga el rol de tecnico
`TR_TICKETS_BEFORE_INSERT` genera el numero de ticket y fuerza que el estado esta abierto 
`TR_TICKETS_BEFORE_UPDATE` valida el flujo de estados, bloquea tickets cerrados y protege los campos que no se puedan modificar
`TR_LOG_MOVEMENTS` registra cada creacion, cambio de estado, asignacion y edicion
`TR_AUDIT_USERS` audita los cambios que en usuarios, sin guardar la contraseña
`TR_AUDIT_REPAIRMAN` audita los cambios en tecnicos
`TR_AUDIT_TICKETS` audita los cambios en tickets
`TR_STATUS_MOVEMENTS_IMMUTABLE` impide modificar o borrar el historial de atencion
`TR_AUDIT_IMMUTABLE` impide modificar o  borrar la auditoria.

# FUN Triggres
`fn_set_updated_at`: asigna la fecha y hora actual al campo de última modificación.
`fn_validate_technician_user`: comprueba que el usuario de un técnico tenga el rol Técnico.
`fn_tickets_before_insert`: genera el número de ticket (`TCK-AAAA-000001`) y fuerza el estado Abierto.
`fn_tickets_before_update`: valida el flujo de estados y protege los campos fijos.
`fn_log_movements`: guarda cada movimiento del ticket en el historial
`fn_audit_row`: guarda en la auditoría solo las columnas que cambiaron (nunca la contraseña).
`fn_prevent_log_changes`: impide actualizar o borrar los registros de historial y auditoría.

## BD_REPORTES_TICKETS - logica de consulta y procesamiento
Esta esta conectada a la  base de datos de BD_CORE_TICKETS meidate postgres fdw para las consultas entra base de datos.

# FUN 
`FN_DAYS_OPEN` Dias transcurridos desde que se creo el ticket, o hasta su cierre
`fn_resolve_actor` identifica el rol de quien ejecuta la accion 

# Views
`VW_TICKET_DETAILS` Ticket completo con nombres 
`VW_PENDING_TICKETS` Tickets Abiertos y En Proceso con dias abierto 
`VW_TICKET_SUMMARY` Cantidad, promedio de dias y listado de numeros por estado 
`VW_TICKET_HISTORY`  Historial de atencion de cada ticket 

# SPs
`SP_CREATE_TICKET` Crea el ticket en estado Abierto y devuelve id y numero 
`SP_UPDATE_TICKET`  Edita titulo y descripcion (Administrador) 
`SP_ASSIGN_TECHNICIAN`  Asigna o reasigna tecnico (Administrador) 
`SP_CHANGE_STATUS`  Cambia el estado (Administrador, o el tecnico asignado) 
`SP_CLOSE_TICKET` Cierra un ticket Resuelto 

`Para usar esta DB tienen que hacer esto:`
crear el `.env` usando el `.env.example`

levantar la base de datos osea el contenedor usando `docker compose up -d`
gracias al init creado la base de datos ya tendra las dos DB, todas las tablas,
SPs, FUN, TRIGGERS, VIEWS, etc.
