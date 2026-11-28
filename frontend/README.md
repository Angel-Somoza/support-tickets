# Frontend - Aplicación de Tickets de Soporte

Aplicación web desarrollada con React 18, usando TypeScript y Vite.
La UI esta basada en Material UI (MUI)
Rutas de la aplicación manejadas por React Router
Las pantallas están divididas en dos partes, el "template" (Page) y el "business logic" (use...ViewModel). En total hay un hook por pantalla.
El sistema de session se maneja mediante una cookie httpOnly generada por la API. En el frontend nunca se guarda el token.

## Estructura

```text
|_ public
|_ src
|_ api            
|_ auth           
|_ components    
|_ pages
|_ create-ticket
|_ home
|_ login
|_ register-user
|_ tickets
|_ users
|_ test          
|_ types
|_ utils
|_ App.tsx
|_ main.tsx
|_ index.html
|_ package.json
|_ vite.config.ts
```

## Ejecutar y probar

Lo ideal es usar Docker para levantar todo. Ver el archivo [nginx/README.md](../nginx/README.md)

Sin docker, pudiendo levantar la API en http://localhost:5080:

npm install
npm run dev


Abrir http://localhost:5173. Todas las llamadas a /api se forwardean automaticamente a la API.

npm test
npm run lint
npm run build


Corre las pruebas con Vitest y Testing Library. npm test.

Pantallas por rol

Administrador - Inicio, Tickets, Crear ticket, Usuarios, Registrar usuario, Editar usuario
Técnico - Inicio, Mis tickets
Solicitante - Inicio, Mis tickets, Crear ticket

El Administrador puede editar, asignar técnico y ver el historial de los tickets desde la lista. 
El Técnico puede cambiar el estado de los tickets y ver su historial. El Solicitante solo puede ver el estado y técnico de sus tickets, además de ver su historial.

## Sesión y rutas

Los roles tienen su pagina de inicio (/admin, /tecnico, /solicitante). Si intentan acceder a otra ruta de otro rol los redirigimos a su ruta.
Si expira la sesión, cualquier request que retorne un 401 redirige a login.
Esto mejora la experiencia aunque realmente la seguridad está manejada por la API en cada endpoint.
Los mensajes de error son del frontend. No se muestran detalles de la API.