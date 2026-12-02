# users-currency-csharp-cqrs

API REST en .NET 10 para usuarios, direcciones y divisas: CRUD de usuarios, direcciones con borrado en cascada, monedas y conversión, y carga masiva de usuarios. Minimal API, CQRS con MediatR, EF Core sobre SQLite e `IDbContextFactory`.

Es la resolución de la prueba técnica de banco. El repositorio es público; el enunciado completo no se versiona. El trabajo se hizo con asistencia de IA: la persona definió el alcance, aprobó cada plan y tomó las decisiones de diseño; el detalle está en [0012](docs/decisiones/0012-asistencia-de-ia.md).

## Requisitos

- SDK de .NET 10.0.115 (lo fija `global.json`).
- `dotnet-ef` 10.0.15 como herramienta local (está en `dotnet-tools.json`).

```bash
dotnet tool restore
```

## Cómo correr

### Local

```bash
dotnet build
dotnet test
ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/Api
```

- La API queda en `http://localhost:5000`.
- Swagger: `http://localhost:5000/swagger`; el documento OpenAPI, en `http://localhost:5000/openapi/v1.json`.
- `dotnet test` corre 27 tests: integración sobre SQLite temporal y unitarios de dominio, redondeo y carga masiva.
- En Development la base `users-currency.db` se crea sola al arrancar: aplica las migraciones y siembra PYG (tasa 1) y USD (tasa 7300). El archivo queda en la raíz del repo.
- La cadena de conexión se puede pisar con `ConnectionStrings__Default`; una ruta relativa se resuelve contra la raíz del repo.

### Con Docker

```bash
cp .env.example .env        # y cambiá API_KEY
docker compose up --build -d
```

- La API queda en `http://localhost:8080` (Swagger en `/swagger`).
- El servicio corre en Development: migra y siembra al arrancar.
- La base vive en el volumen `api-data`; sobrevive a `docker compose down` (sin `-v`).
- Si el 8080 está ocupado: `API_PORT=8088 docker compose up --build -d`.
- Para bajarlo: `docker compose down`. Para borrar también la base: `docker compose down -v`.

## La clave de API

Todo salvo `/health` pide `X-API-KEY`. La de prueba está en `appsettings.json`:

```
dev-only-change-me
```

Fuera de Development la app no arranca con esa clave: la real entra por `ApiKey__Value`. La comparación es en tiempo constante (`CryptographicOperations.FixedTimeEquals`). Sin clave o con una incorrecta, `401`.

```bash
curl -X POST http://localhost:5000/users \
  -H 'X-API-KEY: dev-only-change-me' -H 'Content-Type: application/json' \
  -d '{"name":"Ana Gómez","email":"ana@test.com"}'
# 201 Created, Location: /users/{id}
```

```bash
curl -X POST http://localhost:5000/currency/convert \
  -H 'X-API-KEY: dev-only-change-me' -H 'Content-Type: application/json' \
  -d '{"fromCurrencyCode":"USD","toCurrencyCode":"PYG","amount":100}'
# {"fromCurrency":"USD","toCurrency":"PYG","originalAmount":100,"convertedAmount":730000}
```

## Migraciones

En Development se aplican al arrancar. Fuera de Development, es un paso aparte:

```bash
dotnet ef database update --project src/Application --startup-project src/Api
```

La base queda en `users-currency.db`, en la raíz del repo. La decisión y el porqué están en [0013](docs/decisiones/0013-dbcontext-en-application.md).

## Endpoints

| Método | Ruta | Qué hace |
|---|---|---|
| GET | `/users` | Lista usuarios; `?isActive=true` o `false` filtra |
| POST | `/users` | Crea un usuario |
| GET | `/users/{id}` | Usuario por id |
| PUT | `/users/{id}` | Reemplaza `name`, `email` e `isActive` (los tres obligatorios) |
| DELETE | `/users/{id}` | Borra el usuario y sus direcciones |
| GET | `/users/{userId}/addresses` | Lista las direcciones del usuario |
| POST | `/users/{userId}/addresses` | Crea una dirección |
| PUT | `/addresses/{id}` | Actualiza una dirección |
| DELETE | `/addresses/{id}` | Borra una dirección |
| GET | `/currencies` | Lista monedas |
| POST | `/currencies` | Crea una moneda |
| POST | `/currency/convert` | Convierte un monto entre dos monedas |
| POST | `/users/bulk` | Carga masiva de usuarios |
| GET | `/health` | Estado del servicio (sin clave; chequea la base) |

Respuestas: `201` con `Location` al crear, `200` al leer, modificar o convertir, `204` al borrar, `400` de validación, `401` sin clave, `404` si no existe, `409` si el email o el código de moneda se repiten, `413` si el cuerpo pasa el tope y `429` si ya hay una carga masiva en curso. Los errores son Problem Details (`application/problem+json`). Swagger muestra los códigos reales de cada ruta.

El cuerpo de la carga masiva es el del enunciado (`{ "users": [ ... ] }`); `sample-data/bulk_users_test.json` le agrega `password` para mostrar que se guarda hasheada:

```bash
curl -X POST http://localhost:5000/users/bulk \
  -H 'X-API-KEY: dev-only-change-me' -H 'Content-Type: application/json' \
  --data @sample-data/bulk_users_test.json
# {"total":4,"created":4,"failed":0,"errors":[]}
```

## Qué quedó hecho

- Usuarios (U1–U5): CRUD, filtro por `isActive`, validación, `409` por email duplicado y Problem Details.
- Direcciones (D1–D4): alta, listado, modificación y borrado, con cascada.
- Divisas (C1–C3): listar, crear y convertir con `Task.WhenAll`.
- Carga masiva: `POST /users/bulk` con `Parallel.ForEachAsync`, resultado por ítem y motivos por tipo de error.
- Tests: 27 en verde (integración y unitarios) y `dotnet build` sin warnings.
- OpenAPI con nombres, resúmenes y códigos de estado reales; Swagger UI con `Authorize`.
- Compose con un servicio, health con `MapHealthChecks` y CI en GitHub Actions.

## Qué falta

- **`413` y `429`:** cubiertos por prueba manual y por `scripts/e2e.py`, no por los tests de integración (el `TestServer` no aplica el límite de Kestrel ni reproduce la concurrencia real).
- No hay nada funcional del enunciado pendiente.

## Documentación

- [docs/decisiones/](docs/decisiones/): un registro por decisión, con alternativas y porqué.
- [docs/cqrs.md](docs/cqrs.md): cómo viaja un comando y una consulta por MediatR hasta la base.
- [docs/carga-masiva.md](docs/carga-masiva.md): cómo funciona `POST /users/bulk`, sus topes y sus límites.
- [docs/mejoras-carga-masiva.md](docs/mejoras-carga-masiva.md): la evolución propuesta, con referencias.
- [docs/alternativas.md](docs/alternativas.md): lo que se evaluó y no se hizo.
- [docs/referencias.md](docs/referencias.md): la bibliografía citada.
- [docs/prueba-manual.md](docs/prueba-manual.md): la prueba paso a paso con `curl`.
- [docs/defensa-oral.md](docs/defensa-oral.md): las respuestas cortas para la defensa.
- [docs/backlog.md](docs/backlog.md) y [docs/plans/](docs/plans/): las historias y el plan de cada una.
- [docs/README.md](docs/README.md): el índice de la carpeta.

## Estructura

```
src/Domain/            entidades y comportamiento
src/Application/       comandos, consultas, validadores; AppDbContext y migraciones
src/Infrastructure/    siembra y puesta a punto de la base
src/Api/               endpoints, filtro de la API key y Program.cs
tests/Api.Tests/       tests de integración y unitarios (xUnit v3)
sample-data/           JSON de prueba de la carga masiva
docs/                  decisiones, CQRS, carga masiva, alternativas y planes
```
