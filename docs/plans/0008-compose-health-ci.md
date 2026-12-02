# Plan — 0008: Compose, health real y CI

- **Historia:** como evaluador quiero levantar la API sin el SDK de .NET y ver que el CI corre el build y los tests.
- **Rama:** `feat/0008-add-compose-health-ci`, desde `main` (eede061).
- **Estado:** aprobado el 2026-12-02; PR [#11](https://github.com/gerardo-lopez-dev/users-currency-csharp-cqrs/pull/11).

## Decisiones ya tomadas

- Un solo servicio en compose, con el archivo SQLite en un volumen; `ASPNETCORE_ENVIRONMENT=Development` para migrar y ver Swagger; la clave por `.env` que no va a git (ficha, pregunta 15).
- `/health` con `MapHealthChecks`, sin clave; lo usa el healthcheck del contenedor (ficha, pregunta 14).
- GitHub Actions corre `dotnet build` y `dotnet test` en push y PR (ficha, factor 4).

## Qué se hace

1. **Health real.** `AddHealthChecks().AddCheck<DatabaseHealthCheck>("database")` y `app.MapHealthChecks("/health")` fuera del grupo con API key. El chequeo abre un contexto de la fábrica y hace `CanConnectAsync`: responde `Healthy` (text/plain, `200`) o `Unhealthy` (`503`). Deja de ser el JSON fijo de antes.
2. **Dockerfile.** Multietapa `sdk:10.0` → `aspnet:10.0`: restaura con los `.csproj` copiados (para aprovechar la caché), publica en Release y corre `Api.dll`. Expone 8080, el puerto por defecto de las imágenes de .NET, e instala `curl` solo para el healthcheck.
3. **compose.yaml.** Servicio `api` con `build`, puerto `8080:8080`, `ASPNETCORE_ENVIRONMENT=Development`, `ApiKey__Value=${API_KEY:?...}`, `ConnectionStrings__Default=Data Source=/app/data/users-currency.db` y volumen `api-data:/app/data`. Healthcheck con `curl -fsS http://localhost:8080/health`.
4. **`.env.example`** con `API_KEY=...`; el `.env` real está en `.gitignore`.
5. **CI.** `.github/workflows/ci.yml` con checkout, `setup-dotnet` 10.0.x, `dotnet restore`, `dotnet build -c Release` y `dotnet test -c Release`, en push a `main` y en PR.
6. **Tests.** `HealthTests` pasa a esperar `Healthy` en el cuerpo (sigue en `200`).
7. **README.** Sección de Docker y compose (`.env`, `docker compose up --build`, puerto 8080, volumen y healthcheck) y se actualiza "Qué falta".
8. **AGENTS.** `Estado` al cerrar: la entrega queda completa.

## Archivos

| Archivo | Cambio |
|---|---|
| `src/Infrastructure/DatabaseHealthCheck.cs` | chequeo de la base (nuevo) |
| `src/Api/Program.cs` | `AddHealthChecks` y `MapHealthChecks` |
| `tests/Api.Tests/HealthTests.cs` | cuerpo `Healthy` |
| `Dockerfile` | imagen multietapa (nuevo) |
| `.dockerignore` | sin `bin/`, `obj/`, `.git`, bases ni `.env` (nuevo) |
| `compose.yaml` | servicio, volumen, clave y healthcheck (nuevo) |
| `.env.example` | muestra de `API_KEY` (nuevo) |
| `.github/workflows/ci.yml` | build y tests (nuevo) |
| `README.md` | Docker, compose y "qué falta" |
| `docs/backlog.md` | 0008 `En curso` y cierre |
| `AGENTS.md` | `Estado` al cerrar |

## Commits

1. `docs: add plan for story 0008 and set it in progress`
2. `feat(api): check the database in the health endpoint`
3. `build: add dockerfile and compose for the api`
4. `ci: run build and tests on github actions`
5. `docs: document compose and health in the readme`
6. `docs: close story 0008 in the backlog` — con el enlace al PR.

## Cómo se prueba

- `dotnet build` sin warnings y `dotnet test` 10/10.
- `docker build` y `docker compose up --build -d` con un `.env` local: el healthcheck pasa a `healthy`, `/health` devuelve `Healthy`, la API responde con la clave y la base queda en el volumen. `docker compose down -v` al terminar.
- El workflow se revisa contra los comandos que corren local; el CI real corre en GitHub al pushear a `main` o abrir el PR.

## Preguntas abiertas

Ninguna. Nota: `curl` entra a la imagen solo para el healthcheck; es más claro que armarlo con `/dev/tcp` y no cambia la app.

## Desvíos

- El chequeo quedó en `src/Api/Health/DatabaseHealthCheck.cs` y no en `Infrastructure`: el proyecto de clase no referencia las abstracciones de health de ASP.NET y no se sumó un paquete solo para eso.
- El compose expone `${API_PORT:-8080}` en vez de `8080` fijo: el 8080 de esta máquina ya estaba ocupado por otro servicio. El puerto por omisión sigue siendo 8080.
