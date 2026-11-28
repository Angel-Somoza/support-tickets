# Backend - API de Tickets de Soporte

- API REST en C# usando ASP.NET CORE 8.
- usando la arquitenctura en capas, junto el patron de repositorio y inyeccion de dependencias.
-La autenticación es con JWT guardado en una cookie `httpOnly`.

## Estructura 

```text
|_ src
   |_ Tickets.Api
   |_ Tickets.Business
   |_ Tickets.DataAccess
|_ tests
   |_ Tickets.Tests
|_ .dockerignore
|_ Directory.Build.props
|_ Dockerfile
|_ README.md
|_ Tickets.sln
```

Las dependecias vand e API - BUSINESS - DATAACCESS.

## Ejecutar y probarlo
La forma de probarlo es usando el docker con  [nginx/README.md](../nginx/README.md).
De manera independiente:
`dotnet run --project src/Tickets.Api`
`dotnet test` pruebas unitarias.

## Swagger 
Despues de correr el backend en modo desarrollador cuenta con Swagger.

**Condiciones:**
1. Es necesario que se levante antes la base de datos y configurar `connectionStrings:Core` usando el .env y igual el jwt key para el su uso.
2. Abra http://localhost:5080/swagger
3. Pruebe las apis a su gusto

## Endpoints

Todos van bajo /api

### Autenticación
- `POST /api/auth/login`
- `POST /api/auth/logout`
- `GET /api/auth/me`

### Usuarios y técnicos
- `POST /api/users`
- `GET /api/users?search=&role=&active=`
- `GET /api/users/{id}`
- `PUT /api/users/{id}`
- `GET /api/technicians`

### Tickets
- `POST /api/tickets`
- `GET /api/tickets?search=&status=&unassigned=`
- `GET /api/tickets/{id}`
- `PUT /api/tickets/{id}`
- `PUT /api/tickets/{id}/technician`
- `PUT /api/tickets/{id}/status`
- `GET /api/tickets/{id}/history`
- `GET /api/statuses`

### Salud del servicio
- `GET /health`

## Seguridad aplicada - OWASP Top 10:2025
- Control Access control 
- Security MisConfiguration
- Cryptographic Failures
- Injection 
- Insecure design 
- Aunthentication Failures
- Software Or data Integrity failures
- Mishandling of exceptional Conditions