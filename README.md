# DevBoard

Tablero de tareas full stack con autenticación JWT, API REST y frontend SPA. Proyecto de portafolio enfocado en **calidad, seguridad y entrega**: tests de integración, Docker, CI y documentación de decisiones.

[![CI](https://github.com/mpaucas/devboard/actions/workflows/ci.yml/badge.svg)](https://github.com/mpaucas/devboard/actions/workflows/ci.yml)
[![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![React](https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black)](https://react.dev/)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-17-4169E1?logo=postgresql&logoColor=white)](https://www.postgresql.org/)
[![License](https://img.shields.io/badge/license-MIT-green)](LICENSE)

![Tablero de DevBoard](docs/screenshots/board.png)

## Qué demuestra

- **Backend**: ASP.NET Core 10 con Minimal APIs, EF Core 10, PostgreSQL, Identity y JWT.
- **Seguridad**: access token corto + refresh token rotativo hasheado, revocación, lockout y rate limiting.
- **Frontend**: React 19 + React Router 7 + TanStack Query, con refresh automático de sesión.
- **Calidad**: 9 tests de integración en backend y tests de componentes en frontend.
- **Entrega**: Docker Compose (Postgres + API + Nginx), GitHub Actions y Dependabot.
- **Decisiones**: arquitectura documentada en [ADR](docs/adr).

## Stack

| Capa | Tecnología |
| --- | --- |
| API | ASP.NET Core 10, Minimal APIs, OpenAPI + Scalar |
| Datos | EF Core 10, PostgreSQL 17, migraciones |
| Auth | ASP.NET Identity, JWT HS256, refresh tokens rotativos |
| Frontend | React 19, React Router 7, TanStack Query, Vite 7 |
| Tests | xUnit + WebApplicationFactory + Shouldly · Vitest + Testing Library |
| Infra | Docker multi-stage, Nginx, GitHub Actions, Dependabot |

## Arquitectura

```text
┌──────────────┐        /api/*        ┌────────────────────┐        ┌──────────────┐
│  React SPA   │ ───────────────────► │  ASP.NET Core 10   │ ─────► │  PostgreSQL  │
│  (Vite/Nginx)│ ◄─────────────────── │  Minimal APIs      │ ◄───── │  EF Core     │
└──────────────┘   JSON + JWT Bearer  └────────────────────┘        └──────────────┘
                                              │
                                       Identity + JWT
                                       refresh tokens
```

El backend es un **monolito modular** por features: `Features/Auth` y `Features/Tasks`, cada uno con sus contratos y endpoints. Ver [ADR 0001](docs/adr/0001-modular-monolith.md).

## Empezar con Docker

Requisitos: Docker Desktop.

```sh
cp .env.example .env
# edita JWT_KEY con una cadena aleatoria de 32+ caracteres
docker compose up --build
```

| Servicio | URL |
| --- | --- |
| Frontend | http://localhost:3000 |
| API | http://localhost:8080 |
| OpenAPI (Scalar) | http://localhost:8080/scalar |

Credenciales de demo: **demo@devboard.local / Demo1234**.

## Desarrollo local

Requisitos: .NET 10 SDK y Node.js 22+.

```sh
# API con SQLite (no requiere Docker)
cd backend/DevBoard.Api
dotnet run --urls http://localhost:5080

# Frontend
cd frontend
npm install
npm run dev
```

El proxy de Vite envía `/api` a `http://localhost:5080`. La base SQLite se crea y se siembra automáticamente en desarrollo.

> Para usar PostgreSQL en local, define `Database__Provider=Postgres` y `ConnectionStrings__Default`, luego ejecuta `dotnet tool run dotnet-ef database update`.

## API

| Método | Ruta | Descripción |
| --- | --- | --- |
| `POST` | `/api/auth/register` | Registro y emisión de tokens |
| `POST` | `/api/auth/login` | Login con email y contraseña |
| `POST` | `/api/auth/refresh` | Rotación del refresh token |
| `POST` | `/api/auth/logout` | Revoca el refresh token |
| `GET` | `/api/auth/me` | Usuario autenticado |
| `GET` | `/api/tasks` | Lista con filtros, búsqueda y paginación |
| `GET` | `/api/tasks/{id}` | Detalle de una tarea propia |
| `POST` | `/api/tasks` | Crear tarea |
| `PUT` | `/api/tasks/{id}` | Actualizar título, descripción, prioridad y fecha |
| `PATCH` | `/api/tasks/{id}/status` | Cambiar estado (`Todo`, `InProgress`, `Done`) |
| `DELETE` | `/api/tasks/{id}` | Eliminar tarea |
| `GET` | `/api/health` | Estado del servicio |

Filtros disponibles en `GET /api/tasks`: `status`, `priority`, `q`, `page`, `pageSize`.

## Seguridad

- Contraseñas con `PasswordHasher` de Identity (nunca en claro).
- Access token de 15 minutos; refresh token de 7 días, hasheado con SHA-256.
- Rotación de refresh: el token usado queda revocado y reutilizarlo responde `401`.
- Lockout tras 5 intentos fallidos y rate limiting en endpoints de auth.
- Todas las consultas de tareas filtran por `UserId` (aislamiento entre usuarios).
- Validación de entrada y `ProblemDetails` para errores.
- Secretos por variables de entorno; `Jwt:Key` se valida al arrancar.

Tradeoff conocido: la SPA guarda tokens en `localStorage`. La migración a cookie `HttpOnly` está en el roadmap ([ADR 0002](docs/adr/0002-jwt-refresh-rotation.md)).

## Tests

```sh
# Backend: 9 tests de integración con SQLite en memoria
dotnet test

# Frontend: componentes y almacenamiento de sesión
cd frontend && npm run test:run
```

Cobertura backend: `dotnet test --collect:"XPlat Code Coverage"`.

## CI

`.github/workflows/ci.yml` ejecuta en cada push y PR:

1. **Backend**: restore, build Release, tests + cobertura.
2. **Frontend**: `npm ci`, lint, tests y build.
3. **Docker**: construcción de ambas imágenes.

Dependabot mantiene actualizados NuGet, npm, Docker y las acciones.

## Estructura

```text
devboard/
├─ backend/
│  ├─ DevBoard.Api/
│  │  ├─ Data/            # Entidades, DbContext, seeder y factory de diseño
│  │  ├─ Features/        # Auth y Tasks (contratos + endpoints)
│  │  ├─ Migrations/      # Migraciones PostgreSQL
│  │  ├─ Options/         # JwtOptions
│  │  └─ Services/        # TokenService, claims
│  └─ DevBoard.Api.Tests/ # Tests de integración
├─ frontend/
│  └─ src/
│     ├─ api/             # Cliente con refresh automático
│     ├─ auth/            # Contexto y almacenamiento de sesión
│     ├─ components/      # Layout, tarjetas, modal, badges
│     ├─ pages/           # Login, Register, Board
│     └─ test/            # Vitest + Testing Library
├─ docs/adr/              # Decisiones de arquitectura
├─ docker-compose.yml
└─ .github/workflows/ci.yml
```

## Roadmap

- [ ] Tests con **Testcontainers** contra PostgreSQL real.
- [ ] E2E con **Playwright** (login → crear → mover → eliminar).
- [ ] Refresh token en cookie `HttpOnly` y access token en memoria.
- [ ] Verificación de email y recuperación de contraseña.
- [ ] Despliegue de una demo pública.
- [ ] Notificaciones en tiempo real con SignalR.

## Licencia

MIT © 2026 Michael Paucas
