
# Nginx - Aplicación de Tickets de Soporte

Nginx es nuestro punto de entrada de la aplicación. Aquí se sirve el frontend (que tenemos listo) y se enrutan las llamadas a `/api/` hacia nuestra API (C#). Para arrancar todo utilizamos docker compose, que nos permite lanzar conjuntamente la base de datos, la API y Nginx.

Navegador -> Nginx (port 8080) -> / (Se sirve el frontend de react)
-> /api/... (Se redireccionan a la API de C#, que está en la red interna de Docker)
|
v
(Conexión a PostgreSQL)

Es necesario tener abierto Docker Desktop. También es necesario tener instalado git.

No es necesario instalar .NET, Node o PostgreSQL en nuestro equipo. Todo se compila y ejecuta en los contenedores de Docker.

Para arrancar la aplicación:
1. Accedemos a la carpeta principal del proyecto.
2. Copiamos el fichero .env.example en un fichero .env:
```powershell
copy .env.example .env
```
3. Editamos el fichero .env. En caso de necesitar generar una clave para JWT_KEY podemos usar el siguiente comando:
```powershell
-join ((48..57)+(65..90)+(97..122) | Get-Random -Count 48 | ForEach-Object {[char]$_})
```
4. Ejecutamos los siguientes comandos:
```powershell
docker compose up -d --build
docker compose ps
```
En la primera ejecución puede tardar unos minutos. Una vez que veamos que los servicios db, api y web están en estado healthy (listos), podemos abrir en el navegador:
http://localhost:8080

## Variables que podemos modificar en el fichero .env:

POSTGRES_USER / POSTGRES_PASSWORD: Nombre de usuario y contraseña de la base de datos principal de postgres.
API_DB_PASSWORD: Contraseña de la API para conectar a la base de datos (usuario tickets_api).
REPORTS_SVC_PASSWORD: Contraseña interna de la base de datos que usa el servicio de reportes para consultar la base de datos principal.
DB_PORT: Puerto donde exponemos la base de datos en nuestro equipo. Sólo es accesible desde 127.0.0.1.
DB_TIMEZONE: Zona horaria de la base de datos.
LOAD_DEMO_DATA: Si es true se cargan datos de demostración (usuarios, técnicos, tickets, ...).
JWT_KEY: Clave secreta que se usa para firmar las sesiones de usuario. Tiene que ser de mínimo 32 caracteres.
WEB_PORT: Puerto donde se va a publicar la aplicación web (por defecto 8080).

Ten en cuenta que en las contraseñas no pueden haber punto y coma (;) ni comillas, ya que forman parte de la cadena de conexión.

En caso de haber activado LOAD_DEMO_DATA=true podemos utilizar los siguientes datos de acceso:

Administrador: A1 / Admin#Demo2026
Técnico: T1 / Tecnico#Demo2026
Solicitante: U1 / Solicitante#Demo2026

## Prueba de la aplicación:
1. Accede como Administrador (A1). Crea un nuevo usuario y técnico. Edita alguno de los dos.
2. Crea un nuevo ticket. Edita el ticket y asigna un técnico. Comprueba el historial.
3. Accede como Técnico (T1). Sólo deberás ver los tickets asignados a ti. Modifica el estado.
4. Accede como Solicitante (U1). Crea tickets. Verás el estado actual y a quien está asignado. Comprueba el historial.
5. En la ruta /admin/tickets intenta recargar la página. Debería seguir mostrando la misma pantalla.

También podemos comprobar las cabeceras de seguridad de la conexión:
```powershell
curl.exe -I http://localhost:8080
```

## Para ejecutar las pruebas automáticas:

Pruebas backend: Accedemos a la carpeta backend y ejecutamos dotnet test.
Pruebas frontend: Accedemos a la carpeta frontend y ejecutamos npm test.
Pruebas base de datos: Consultar el fichero database/README.md (carpeta database/tests).

Qué hace el fichero de configuración de Nginx (default.conf):

Sirve el frontend. En caso de que no se encuentre la ruta devolverá index.html (para que las rutas de react funcionen correctamente, sobre todo en recargas de página).
Proxy de las llamadas a /api/. Redirigirá a la API (api:8080) que está en la red de Docker. El navegador sólo se conecta a Nginx. La API no está expuesta.
Cabeceras de seguridad (OWASP). Por ejemplo "nosniff" para evitar cargar iframes. También se configuran políticas de referencia (referrer) y de contenido (Content-Security-Policy) y de permisos (Permissions-Policy).
Límite de peticiones. Máximo 20 por segundo por IP. Se permite una ráfaga de 40.
Otros parámetros: Compresión gzip. Se oculta la versión del servidor. Se limita el tamaño de las peticiones (1MB). Se configura la caché del navegador para los ficheros de assets (un año). Se arranca sin permisos de administrador (nginx-unprivileged). Escucha en el puerto 8080.

## Archivos de configuración:

Dockerfile: Se usa para compilar el frontend. Se coloca en una imagen de nginx.
Dockerfile.dockerignore: Qué carpetas ignorar en la construcción de la imagen.
default.conf: Configuración principal del servidor nginx.

La aplicación funciona en http (localhost). En caso de querer publicar con nuestro dominio propio tenemos que añadir la configuración de HTTPS (certificado SSL) y cabecera HSTS en este archivo.

## Comandos útiles:

Ver logs de la API (últimas 40 líneas):
```powershell
docker compose logs api --tail 40
```
Ver logs de la aplicación web (últimas 40 líneas):
```powershell
docker compose logs web --tail 40
```
Detener los contenedores:
```powershell
docker compose down
```
Detener los contenedores y eliminar los volúmenes (datos de la base de datos):
```powershell
docker compose down -v
```
Cuando se ejecuta docker compose down -v y se vuelven a levantar los contenedores se recreará la base de datos (desde 0).
Soluciones comunes a problemas:

Error "JWT_KEY is missing a value": Comprobar que en el fichero .env tenemos un valor para JWT_KEY.
El servicio api no alcanza a estar healthy: Mirar los logs de la API (docker compose logs api --tail 40). Muchas veces es un error en alguna contraseña del fichero .env.
El puerto está en uso: Hay otro programa que está usando el puerto que se quiere asignar. Se puede modificar en el fichero .env (WEB_PORT o DB_PORT).
Modifico alguna contraseña y no funciona: Los datos de la base de datos guardan las contraseñas con las que se ha creado inicialmente. Para que tenga efecto hay que eliminar los datos de la base de datos (con docker compose down -v) y volver a levantar todo.
No veo los últimos cambios en la aplicación: Hay que reconstruir los contenedores (docker compose up -d --build) y forzar la recarga en el navegador (Ctrl + F5).