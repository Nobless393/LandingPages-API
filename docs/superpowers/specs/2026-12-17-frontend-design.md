# Frontend de LandingPages: diseño

Fecha: 17/12/2026 · Estado: aprobado por Alexander en la conversación

## Para qué
Poder ver y probar la API en local con una interfaz real, y enseñar el proyecto completo en GitHub (portafolio). Quien abra el repo debe poder arrancarlo y recorrer el flujo: crear producto → campaña → landing → un visitante deja un lead → un asesor lo gestiona.

## Objetivos
- Landing pública que se pinta desde la API y envía leads.
- Panel de administración para el flujo principal, respetando los roles de la API.
- Arrancable en local con `npm install && npm run dev` contra la API en `dotnet run`.

## No objetivos (por ahora)
- Gestión de usuarios y roles (alta, edición). Fase 2.
- Editor visual del formulario (arrastrar campos). Se edita el JSON con vista previa.
- Despliegue en hosting.

## Anti-objetivos
- Que el front dependa del proyecto .NET para compilar o servirse.
- Secretos reales en el repo (la API key va en `.env.local`, ignorado por git; solo `.env.example` se sube).
- Que un rol vea acciones que la API le va a rechazar.

## Restricciones encontradas en la API
- CORS ya permite `http://localhost:5173` (`AllowedOrigins`).
- La API corre en `http://localhost:5128` (perfil `http`).
- La landing pública usa la cabecera `X-Api-Key`. En un SPA esa clave es visible en el navegador; aceptado para la demo (solo permite crear leads y leer datos públicos, con rate limit).
- `FormDefinitionJson` y `ResponseDataJson` son texto libre: la API no impone esquema. Lo define el front (abajo).
- Crear/editar landing es `multipart/form-data` con `Image` opcional; las imágenes se sirven en `/Files/...` desde la API.
- Errores en formato ProblemDetails (`title`, `detail`, y `errors` en validaciones).
- Estados de lead 1–8 con reglas de transición en `LeadStatus.CanTransition`; el front replica la regla solo para mostrar opciones, la API sigue siendo quien decide.

## Enfoques considerados
1. **Carpeta `frontend/` en el mismo repo, app independiente** (elegido). Todo visible en un repo, un `docker compose` puede levantarlo todo, cada parte con su build y su CI.
2. Repo aparte: separación total, pero hay que enlazar y configurar dos repos; sin ventaja para un equipo de una persona.
3. Servido desde la API (`wwwroot` / plantilla React + ASP.NET): ata la API a una UI y complica desplegar cada parte. Descartado.

Tecnología elegida por Alexander: React + Vite. Calls de implementación (de Claude): TypeScript, React Router, TanStack Query, Vitest + Testing Library, CSS propio sin librería de componentes pesada.

## Diseño

### Esquema del formulario de la landing (`FormDefinitionJson`)
```json
{ "fields": [
  { "name": "nombre", "label": "Nombre", "type": "text", "required": true },
  { "name": "email", "label": "Correo", "type": "email", "required": true },
  { "name": "telefono", "label": "Teléfono", "type": "tel" },
  { "name": "pais", "label": "País", "type": "country" },
  { "name": "ciudad", "label": "Ciudad", "type": "city" },
  { "name": "tipoDoc", "label": "Tipo de documento", "type": "idType" },
  { "name": "mensaje", "label": "Mensaje", "type": "textarea" },
  { "name": "plan", "label": "Plan", "type": "select", "options": ["Básico", "Pro"] }
]}
```
Tipos: text, email, tel, number, textarea, select, checkbox, country, city, idType (los tres últimos cargan los catálogos de `/master`). También se acepta la forma corta `{"fields":["nombre","email"]}` (campo de texto con etiqueta = nombre). JSON inválido → la landing muestra un formulario mínimo (nombre + email) y el panel avisa del error.
`ResponseDataJson` del lead = objeto `{ nombreCampo: valor }`.

### Landing pública — `/l/:productName` y `/l/id/:landingId`
Imagen, título, descripción y formulario dibujado desde el JSON. Casilla obligatoria de aceptación de términos. Aviso de cookies que llama a `/cookies/register-cookie` al aceptar o rechazar. Al enviar: `POST /lead/addlead` con landingId, campaignId, responseDataJson y hasAcceptedTerms; pantalla de gracias. Landing oculta o inexistente → página "no disponible". Rate limit (429) → mensaje "inténtalo en un minuto".

### Panel — `/admin`
- **Login** con usuario y contraseña. Tokens en `localStorage`; ante un 401 se intenta `/auth/refresh` una vez y se reintenta; si falla, vuelta al login. Cambio de contraseña desde el menú de usuario.
- **Menú según rol** (roles del `AuthResponse`):
  - Admin/Manager: Leads (todos), Campañas, Landings, Productos.
  - Designer: Campañas, Landings, Productos.
  - Agent: Mis leads.
- **Productos**: listado y alta.
- **Campañas**: listado, alta, edición (nombre, activa, producto), borrado con confirmación; 409 por nombre duplicado o dependencias se muestra en el formulario.
- **Landings**: listado con estado y visibilidad; alta/edición con imagen y editor del JSON con vista previa en vivo del formulario; publicar/ocultar (`/landingPW`); enlace "ver landing pública"; borrado con confirmación.
- **Leads**: tabla con filtros por estado, campaña y asignado/sin asignar; ficha del lead con los datos del formulario, el historial y un formulario para registrar una gestión (estado siguiente permitido + descripción). Admin/Manager pueden asignar asesor (lista de `/user/getallusers`). Agent ve solo `/lead/assigned/{userId}`.

### Aspecto
Sobrio y profesional, legible, responsive. La landing pública con un estilo propio más visual que el panel.

### Arranque y repo
- `frontend/` con `.env.example` (`VITE_API_URL=http://localhost:5128`, `VITE_API_KEY=`).
- README del front y sección nueva en el README principal.
- Workflow de CI para el front (lint, tipos, tests, build), separado del de .NET.
- Servicio `web` opcional en `docker-compose.yml` (fase posterior si complica).

## Queda a criterio del constructor
Estructura de carpetas interna, componentes, nombres, estilos concretos, mensajes de error exactos.
