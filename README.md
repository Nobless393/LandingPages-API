# LandingPages API

[![CI](https://github.com/Nobless393/LandingPages-API/actions/workflows/ci.yml/badge.svg)](https://github.com/Nobless393/LandingPages-API/actions/workflows/ci.yml)
[![Frontend](https://github.com/Nobless393/LandingPages-API/actions/workflows/frontend.yml/badge.svg)](https://github.com/Nobless393/LandingPages-API/actions/workflows/frontend.yml)

API REST en **.NET 8** para gestionar **campañas de marketing, landing pages y leads** (contactos que llegan desde los formularios de las landings), con un pequeño CRM para que los asesores gestionen cada lead.

Proyecto personal de **Jason Alexander Castillo Rojas**.

## Qué hace

- **Campañas y productos**: cada campaña promociona un producto y tiene asesores asignados.
- **Landing pages**: título, descripción, imagen y la definición del formulario en JSON. Se pueden publicar u ocultar.
- **Leads**: el formulario público de una landing envía el lead con una API key. El lead se guarda siempre y se avisa por email a los asesores de la campaña.
- **Gestión de leads**: asignación a asesores e historial de estados, con una máquina de estados (Nuevo → En seguimiento → … → Cerrado).
- **Usuarios y roles**: Admin, Manager, Designer y Agent, con permisos por endpoint.
- **Consentimiento y cookies**: se registra la aceptación de términos y la de cookies.

## Tecnologías

| Área | Herramientas |
|---|---|
| API | ASP.NET Core 8, Minimal APIs con **Carter**, Swagger/OpenAPI |
| Arquitectura | Clean Architecture (Domain, Application, Contracts, Persistence, Api), CQRS con **MediatR**, patrón Result |
| Datos | **Entity Framework Core 8** + SQL Server, migraciones |
| Seguridad | ASP.NET Core Identity, **JWT** + refresh tokens, API key, políticas por rol, bloqueo por intentos fallidos, rate limiting |
| Validación | **FluentValidation** (pipeline de MediatR) |
| Otros | Serilog, MailKit (SMTP), Docker (las imágenes se validan leyendo su cabecera, sin librerías externas) |
| Tests | xUnit, FluentValidation.TestHelper, WebApplicationFactory + SQLite en memoria, coverlet, GitHub Actions |

## Estructura

```
LandingPages.Domain          Entidades, reglas del dominio (LeadStatus), Result/Error
LandingPages.Contracts       DTOs de entrada/salida, errores, constantes (roles y políticas)
LandingPages.Application     Casos de uso (commands/queries + handlers), validadores, behaviors
LandingPages.Persistence     EF Core, repositorios, Identity, JWT, email SMTP, seeder
LandingPages.Infrastructure  Punto de extensión para servicios externos
LandingPages.Api             Endpoints (Carter), configuración, middleware
LandingPages.Tests           Pruebas unitarias (Unit/) y de integración (Integration/)
frontend/                    Interfaz web en React + Vite: landing pública y panel de gestión
```

## Cómo arrancarlo

### Opción A: Docker (API + SQL Server)

```bash
cp .env.example .env      # rellena las claves
docker compose up --build
```

- Swagger: http://localhost:8080/swagger
- Usuario inicial: `admin`, con la contraseña que pusiste en `ADMIN_PASSWORD`.

### Opción B: Visual Studio / `dotnet run`

1. Ten SQL Server (o LocalDB) disponible.
2. Configura los secretos con **user-secrets** (nunca en `appsettings.json`):

```bash
cd LandingPages.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\\MSSQLLocalDB;Database=LandingPages;Trusted_Connection=True;TrustServerCertificate=True"
dotnet user-secrets set "JwtSettings:Secret" "una-clave-larga-de-al-menos-32-caracteres"
dotnet user-secrets set "ApiKeySettings:Secret" "mi-api-key-para-las-landings"
dotnet user-secrets set "SeedAdmin:Password" "Admin-Cambiame-123!"
```

3. `dotnet run --project LandingPages.Api` y abre `/swagger`.

Al arrancar, la API aplica las migraciones y crea los roles, los estados de los leads y el primer administrador. En **Development**, si no configuras `SeedAdmin:Password`, genera una contraseña temporal y la muestra **una sola vez** en la consola.

#### Datos de ejemplo (solo Development)

Con `DemoData:Enabled = true` (ya activado en `appsettings.Development.json`) y una base de datos **sin productos**, la API crea al arrancar un escenario completo para probar el panel:

- 3 productos (`Ingles`, `Marketing`, `Fotografia`), 3 campañas (una inactiva) y 3 landings con imagen (una oculta).
- 14 leads repartidos por todos los estados, con su historial de gestiones.
- 4 usuarios, todos con la contraseña `Demo-1234!`:

| Usuario | Rol | Qué ve |
|---|---|---|
| `manager.demo` | Manager | Todos los leads, reparto a asesores, contenido y su equipo de asesores |
| `disenadora.demo` | Designer | Productos, campañas y landings (no ve leads) |
| `asesor1.demo` | Agent | Solo sus leads asignados |
| `asesor2.demo` | Agent | Otro asesor, con leads de otras campañas |

Si tu base de datos ya tiene productos no se crea nada (para no mezclar datos). Para verlos, borra la base de datos (`dotnet ef database drop --project LandingPages.Persistence --startup-project LandingPages.Api`) y vuelve a arrancar. En producción la opción no está activada.

### Tests

```bash
dotnet test LandingPages.Tests
```

**188 pruebas** y **~93 % de cobertura de líneas** (sin contar las migraciones). No hace falta SQL Server: los tests levantan la API completa con SQLite en memoria y sustituyen el SMTP por un buzón falso.

| Tipo | Qué cubre |
|---|---|
| **Unitarias** (`Tests/Unit`) | Máquina de estados de los leads, reglas de acceso, validadores, validación de imágenes, API key, refresh tokens, JWT, `Result` y su mapeo a códigos HTTP, envío SMTP y almacenamiento de imágenes |
| **Integración** (`Tests/Integration`) | Todos los flujos HTTP: login, bloqueo, refresh y cambio de contraseña; usuarios y roles; productos, campañas y landings (con imágenes); leads de punta a punta (llegada, aviso por email, asignación, estados, historial); permisos por rol; cookies; catálogos; rate limiting; Swagger y formato de errores |

Para medir la cobertura:

```bash
dotnet test LandingPages.Tests --collect "XPlat Code Coverage" --settings LandingPages.Tests/coverage.runsettings
```

En cada push, **GitHub Actions** compila, ejecuta las pruebas y comprueba que no haya paquetes con vulnerabilidades conocidas.

## Frontend

En la carpeta [`frontend/`](frontend/README.md) hay una interfaz en **React + TypeScript + Vite** que usa esta API:

- **Landing pública** (`/l/{producto}`): pinta la landing, dibuja el formulario desde su JSON y envía el lead con la API key.
- **Panel** (`/admin`): login con JWT, productos, campañas, landings con vista previa y gestión de leads según el rol.

Para arrancarlo, con la API funcionando:

```bash
cd frontend
cp .env.example .env.local   # pon la misma API key que ApiKeySettings:Secret
npm install
npm run dev                  # http://localhost:5173
```

Más detalles, y el formato del formulario de las landings, en [`frontend/README.md`](frontend/README.md).

## Configuración

| Clave | Para qué sirve |
|---|---|
| `ConnectionStrings:DefaultConnection` | Conexión a SQL Server |
| `JwtSettings:Secret` | Clave para firmar los JWT (mínimo 32 caracteres) |
| `ApiKeySettings:Secret` | API key de los formularios públicos (cabecera `X-Api-Key`) |
| `SeedAdmin:UserName / Email / Password` | Primer administrador |
| `Smtp:*` | Envío de emails. Si `Smtp:Host` está vacío, los correos solo se registran en el log |
| `AllowedOrigins` | Orígenes permitidos por CORS, separados por coma |
| `RateLimiting:PublicFormsPerMinute` | Límite por IP para login y formularios públicos |
| `Swagger:Enabled` | Muestra Swagger fuera de Development |
| `ReverseProxy:TrustAll` | Confía en `X-Forwarded-For` (solo detrás de un proxy propio) |

El orden de prioridad es el habitual de .NET: `appsettings.json` < `appsettings.{Entorno}.json` < user-secrets < variables de entorno (`.env`).

## Seguridad y permisos

| Quién | Qué puede hacer |
|---|---|
| **API key** (landing pública) | Enviar leads, registrar cookies, leer una landing, productos y catálogos |
| **Agent** | Ver y gestionar **solo sus leads** asignados |
| **Designer** | Crear y editar productos, campañas y landings |
| **Manager** | Lo anterior, más ver todos los leads, asignarlos y editarlos, y crear y editar asesores (solo rol Agent) |
| **Admin** | Todo, incluida la gestión de usuarios de cualquier rol. Siempre debe quedar al menos un Admin activo: la API no deja desactivar ni quitar el rol al último (409) |

- Login: mismo mensaje para usuario inexistente o contraseña incorrecta, y bloqueo de 15 minutos tras 5 intentos.
- Refresh tokens guardados como hash SHA-256 y rotados en cada uso.
- El formulario público no puede elegir asesor ni estado del lead.
- Imágenes: se valida el tamaño, la extensión y el contenido real, y se guardan con un nombre aleatorio.

## Endpoints principales

| Método | Ruta | Acceso |
|---|---|---|
| POST | `/api/v1/auth/login` · `/refresh` · `/change-password` | Público / usuario |
| POST | `/api/v1/lead/addlead` | API key |
| GET | `/api/v1/lead/getleads` · `/unassignedLeads` | Admin, Manager |
| GET | `/api/v1/lead/{id}` · `/assigned/{userId}` | Todos (solo lo propio si es Agent) |
| PUT | `/api/v1/lead/assign-user` · `/updatestatus?leadId=` | Admin, Manager |
| POST | `/api/v1/leadstatushistory/handlingLead` | Todos (solo lo propio si es Agent) |
| CRUD | `/api/v1/campaign` · `/api/v1/landing` · `/api/v1/product` | Admin, Manager, Designer |
| GET | `/api/v1/landing/landing-by-product/{nombre}` | API key |
| CRUD | `/api/v1/user` | Admin (cualquier rol) · Manager (solo usuarios Agent) |

La documentación completa está en Swagger.

## Notas

- **MediatR 13+** tiene licencia dual: es gratis para uso personal y para empresas pequeñas (edición Community), pero para uso comercial pide una clave. Sin clave la API funciona igual y solo muestra un aviso en el log.
