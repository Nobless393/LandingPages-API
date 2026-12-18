# LandingPages — Frontend

Interfaz web de la [API LandingPages](../README.md), hecha con **React 18 + TypeScript + Vite**.

Tiene dos partes:

- **Landing pública** (`/l/{producto}` o `/l/id/{landingId}`): muestra la landing y dibuja su formulario a partir del JSON guardado en la API. También tiene el aviso de cookies y la aceptación de términos, y envía el lead.
- **Panel de gestión** (`/admin`): login con JWT y renovación automática del token. Desde ahí se gestionan productos, campañas y landings (con vista previa del formulario en vivo), los leads (filtros, ficha, historial, cambios de estado y asignación de asesor) y los **usuarios**: el Admin crea usuarios de cualquier rol y el Manager da de alta a sus asesores (rol Agent). Cada rol ve solo lo que la API le permite.

| Tecnología | Para qué |
|---|---|
| React Router 6 | Rutas públicas y del panel, rutas protegidas por rol |
| TanStack Query 5 | Datos del servidor, caché y recarga tras cada cambio |
| Vitest + Testing Library | Pruebas de componentes y de la lógica |
| CSS propio | Sin librería de componentes |

## Cómo arrancarlo

Requisitos: **Node 20+** y la API funcionando (ver el README principal).

```bash
cd frontend
cp .env.example .env.local   # en Windows: copy .env.example .env.local
npm install
npm run dev
```

Abre http://localhost:5173.

En `.env.local`:

| Variable | Valor |
|---|---|
| `VITE_API_URL` | URL de la API. Con `dotnet run` es `http://localhost:5128`; con Docker, `http://localhost:8080` |
| `VITE_API_KEY` | La misma clave que `ApiKeySettings:Secret` de la API (o `API_KEY` en el `.env` de Docker) |

La API ya permite CORS desde `http://localhost:5173` (`AllowedOrigins` en `appsettings.json`).

## Probar el flujo completo

**Lo más rápido:** arranca la API en Development con una base de datos vacía. Se crean datos de ejemplo (productos, campañas, landings, 14 leads y 4 usuarios con contraseña `Demo-1234!`). En la portada (`/`) y en el login verás esos usuarios; en el login basta con pulsar uno para rellenar el formulario. Prueba `/l/Ingles` para ver una landing publicada.

Para hacerlo a mano desde cero:

1. Entra en `/admin` con el usuario `admin` y la contraseña del seed (`SeedAdmin:Password`).
2. **Productos**: crea un producto, por ejemplo `Ingles`.
3. **Campañas**: crea una campaña activa para ese producto.
4. **Landings**: crea una landing para la campaña, con imagen opcional y el formulario en JSON. A la derecha verás la vista previa. Déjala publicada.
5. Abre `/l/Ingles` (o el botón **Ver** de la landing), rellena el formulario y envíalo.
6. En **Leads** aparece el lead nuevo. Ábrelo, asígnale un asesor y registra gestiones: solo se ofrecen los estados a los que se puede pasar desde el actual.

> Para asignar un lead, el asesor tiene que estar activo y vinculado a la campaña del lead (lo exige la API).

## Problemas frecuentes

| Lo que ves | Causa probable | Solución |
|---|---|---|
| La landing dice **«La landing no puede leer la API»** | Falta la API key o no coincide | Pon en `VITE_API_KEY` el mismo valor que `ApiKeySettings:Secret` y reinicia `npm run dev` |
| **«No se puede conectar con la API»** con la API arrancada | La API se lanzó con el perfil **https** de Visual Studio: redirige `http://localhost:5128` a https antes de aplicar CORS y el navegador bloquea la llamada | Arranca la API con el perfil **http** (`dotnet run --launch-profile http`) o pon `VITE_API_URL=https://localhost:7111` |
| Te saca del panel o el formulario responde **«demasiadas solicitudes»** | Login, refresh, leads y cookies comparten el límite `RateLimiting:PublicFormsPerMinute` (20/min por IP), y en local todo sale de la misma IP | Espera un minuto o sube el límite en tus user-secrets mientras pruebas |
| Cambias `.env.local` y no pasa nada | Vite solo lee las variables al arrancar | Para y vuelve a lanzar `npm run dev` |

## Formato del formulario de una landing

En el editor de landings el formulario se monta con la pestaña **Campos**:
- **Botones de campos prediseñados:** Nombre, Correo, Teléfono, País y ciudad, Documento, Mensaje y Acepto novedades.
- **Campo en blanco**, para cualquier otro dato.
- **En cada fila:** la etiqueta, el tipo, si es obligatorio, subir, bajar y eliminar. Las listas de opciones se rellenan en la propia fila.
- **Nombre interno:** se genera solo a partir de la etiqueta (`Nombre completo` → `nombre_completo`).
- **Pestaña Avanzado (JSON):** muestra lo mismo como texto y se puede editar a mano. Las dos pestañas están sincronizadas.
- **Campos que ya existían:** al cambiarles la etiqueta conservan su nombre interno, para que los leads que ya llegaron sigan usando la misma clave.
- **Cómo se guarda:** el JSON se guarda tal cual. Si contiene cosas que el editor visual no entiende (un tipo desconocido, una propiedad como `placeholder`), aparece un aviso. Se conservan mientras no se toque ese formulario desde la pestaña Campos.

La API guarda `FormDefinitionJson` como texto. El frontend entiende este formato:

```json
{
  "fields": [
    { "name": "nombre", "label": "Nombre", "type": "text", "required": true },
    { "name": "email", "label": "Correo", "type": "email", "required": true },
    { "name": "pais", "label": "País", "type": "country" },
    { "name": "ciudad", "label": "Ciudad", "type": "city" },
    { "name": "plan", "label": "Plan", "type": "select", "options": ["Básico", "Pro"] }
  ]
}
```

- **Tipos:** `text`, `email`, `tel`, `number`, `textarea`, `select` (con `options`), `checkbox`, `country`, `city` e `idType`. Los tres últimos cargan los catálogos de `/api/v1/master`.
- **Forma corta:** también vale `{"fields": ["nombre", "email"]}`.
- **Errores:** si el JSON no es válido, la landing muestra un formulario mínimo (nombre y correo) y el editor avisa del problema.
- **Lo que se envía:** el lead se manda como `{ "nombreCampo": valor, ... }` en `ResponseDataJson`. Los campos de catálogo (país, ciudad, tipo de documento) se envían con su nombre visible (`"España"`), no con el código, para que el asesor y el correo de aviso lo lean bien.

## Scripts

| Comando | Qué hace |
|---|---|
| `npm run dev` | Servidor de desarrollo |
| `npm test` | Pruebas (Vitest) |
| `npm run lint` | ESLint |
| `npm run typecheck` | Comprobación de tipos |
| `npm run build` | Build de producción en `dist/` |

En cada push que toque `frontend/`, el workflow `.github/workflows/frontend.yml` ejecuta lint, tipos, pruebas y build.

## Estructura

```
src/
  api/          cliente HTTP (JWT, refresh, API key), tipos de la API y una función por endpoint
  domain/       lógica pura: esquema del formulario, estados de lead, permisos por rol
  auth/         sesión, login y rutas protegidas
  components/   formulario dinámico, modales, avisos
  features/     pantallas: public, admin, products, campaigns, landings, leads
```

## Nota sobre la API key

La landing pública llama a la API con la cabecera `X-Api-Key`. En una aplicación de navegador esa clave es visible para quien inspeccione la página. Con esa clave solo se pueden enviar leads, registrar cookies y leer datos públicos, y la API limita las peticiones por IP. Para una demo es aceptable. En producción conviene servir la landing desde un backend propio o un proxy que añada la clave.
