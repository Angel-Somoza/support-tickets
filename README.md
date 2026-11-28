# sistema de gestion de tickets interno

Aplicacion Web para regisrar, asignar y dar seguimientos a tickets de soporte en una empresa.
**Tiene 3 roles** Administrador, tecnico y solicitante.

## Estructura del proyecto (Raiz)
|_ backend
|_ database
|_ frontend
|_ nginx
|_ .env
|_ .env.example
|_ .gitattributes
|_ .gitignore
|_ docker-compose.yml
|_ README.md

**Tecnologias:** 
- C#(ASP.NET Core 8) 
- React 
- Postgres SQL 16 
- Docker 
- Nginx

## Funcionalidades 
Registrar, editar, listar usuarios.
Crear, editar y consulta de los tickets.
Asignar tickets a tecnicos y manejo de cambios de estado.
Consultar el historial de atencion de cada ticket.

## Iniciar la aplicacion web 
1. Copiar el `.env.example` y crear su propio `.env` colocar sus contrsenas y crear su JWT.
2. Lentar todo con `docker compose up -d --build`
3. Probar desde la ruta http://localhost:8080

La guia de como levantarlo y probarlo la aplicacion esta en [nginx/README.md](nginx/README.md).


## Base de Datos 

Se usa PostgreSQL 16 en contenedor el cual esta dividida en dos bases independiente.
- **BD_CORE_TICKETS:** toda la informacion ransaccional, con sus llaves, restricciones, triggers y auditoria.
- **BD_REPORTES_TICKETS:** La logica detras de la consulta y procesos. Consulta a la primera base de datos usando `postgres_fdw`.

Toda la construccion de la base de datos detallado en [database/README.md](database/README.md).

## Credenciales de prueba
- Codigo:
`A1` - Admin
`T1` - Tecnico 
`U1` - Solicitante
- contraseña:
`Admin#Demo2026`
`Tecnico#Demo2026`
`Solicitante#Demo2026`