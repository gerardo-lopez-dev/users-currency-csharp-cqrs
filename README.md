# users-currency-csharp-cqrs

API REST en .NET 10 para usuarios, direcciones y divisas: CRUD de usuarios, direcciones con borrado en cascada, monedas y conversión, y carga masiva de usuarios. Minimal API, CQRS con MediatR, EF Core sobre SQLite e `IDbContextFactory`.

Es la resolución de la prueba técnica de banco: el repositorio es público y el enunciado completo no se publica en él.

El proyecto se desarrolló con asistencia de IA: la IA propuso y escribió el primer borrador de código, tests y documentos, y la persona definió el alcance, aprobó cada plan y tomó las decisiones de diseño. El detalle está en [decisiones/0012-asistencia-de-ia.md](docs/decisiones/0012-asistencia-de-ia.md).

## Requisitos

- SDK de .NET 10.0.115 (lo fija `global.json`).
- `dotnet-ef` 10.0.15 como herramienta local (está en `dotnet-tools.json`).

```bash
dotnet tool restore
```

## Cómo correr

```bash
dotnet build
dotnet test
ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/Api
```

- La API queda en `http://localhost:5000`.
- Swagger: `http://localhost:5000/swagger`; el documento OpenAPI, en `http://localhost:5000/openapi/v1.json`.
- `dotnet test` corre 10 tests de integración; cada uno usa su propio SQLite temporal en `/tmp` y no toca la base de desarrollo.
- En Development la base `users-currency.db` se crea sola al arrancar: aplica las migraciones (`MigrateAsync`) y siembra PYG (tasa 1) y USD (tasa 7300). El archivo queda en la raíz del repo, sin importar desde dónde corras.
- Fuera de Development no se migra al arrancar: usá `dotnet ef database update --project src/Application --startup-project src/Api`.
- La cadena de conexión se puede pisar con `ConnectionStrings__Default`; una ruta relativa se resuelve contra la raíz del repo.

## Con Docker

```bash
cp .env.example .env        # y cambiá API_KEY
docker compose up --build -d
```

- La API queda en `http://localhost:8080` (Swagger en `/swagger`).
- El servicio corre en Development: aplica las migraciones y siembra al arrancar, y muestra Swagger.
- La base vive en el volumen `api-data`, así sobrevive a `docker compose down` (sin `-v`).
- El healthcheck del contenedor pega en `/health`; `docker compose ps` lo muestra como `healthy`.
- Si el 8080 de tu máquina está ocupado, cambiá el puerto del host: `API_PORT=8088 docker compose up --build -d`.
- Para bajarlo: `docker compose down`. Para borrar también la base: `docker compose down -v`.

## La clave de API

Todo salvo `/health` pide `X-API-KEY`. La de prueba está en `appsettings.json`:

```
dev-only-change-me
```

En Development la app arranca con esa clave. Fuera de Development no arranca si la clave falta o sigue siendo la de prueba: la real entra por la variable de entorno `ApiKey__Value`.

```bash
ASPNETCORE_ENVIRONMENT=Production ApiKey__Value=una-clave-real dotnet run --project src/Api
```

La comparación es en tiempo constante (`CryptographicOperations.FixedTimeEquals`). Sin clave o con una incorrecta, `401`.

## Pruebas de punta a punta

Con la API levantada (local o en Docker), el script `scripts/e2e.py` recorre todos los endpoints y manda cargas masivas grandes desde archivos JSON. Usa solo Python 3, sin instalar nada:

```bash
python3 scripts/e2e.py                                   # http://localhost:5000
python3 scripts/e2e.py --base-url http://localhost:8080 --api-key <API_KEY del .env>
python3 scripts/e2e.py --batches 20                      # 20 archivos de 1.000 usuarios
```

- Verifica CRUD, validaciones, `409`/`404`, cascada, conversión, carga masiva con inválidos y repetidos mezclados, y los topes (`400`, `413`, `429`).
- Cada corrida usa un id propio en los emails, así que se puede repetir sobre la misma base; al final borra los usuarios que creó.
- Una carga de 1.000 usuarios con contraseña tarda unos 15 s (el hash PBKDF2 es CPU pura); es normal.
- Termina con código 0 si todo pasó y 1 si algo falló. `--help` lista las opciones.

## Endpoints

| Método | Ruta | Qué hace |
|---|---|---|
| GET | `/users` | Lista usuarios; `?isActive=true` o `false` filtra |
| POST | `/users` | Crea un usuario |
| GET | `/users/{id}` | Usuario por id |
| PUT | `/users/{id}` | Actualiza `name`, `email` o `isActive` |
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

Respuestas: `201` con `Location` al crear, `200` al leer, modificar o convertir, `204` al borrar, `400` de validación, `401` sin clave, `404` si no existe, `409` si el email o el código de moneda se repiten, `413` si el cuerpo pasa el tope y `429` si ya hay una carga masiva en curso. Los errores son Problem Details (`application/problem+json`).

### Ejemplos

```bash
curl http://localhost:5000/currencies -H 'X-API-KEY: dev-only-change-me'
```

```bash
curl -X POST http://localhost:5000/currency/convert \
  -H 'X-API-KEY: dev-only-change-me' -H 'Content-Type: application/json' \
  -d '{"fromCurrencyCode":"USD","toCurrencyCode":"PYG","amount":100}'
# {"fromCurrency":"USD","toCurrency":"PYG","originalAmount":100,"convertedAmount":730000}
```

```bash
curl -X POST http://localhost:5000/users \
  -H 'X-API-KEY: dev-only-change-me' -H 'Content-Type: application/json' \
  -d '{"name":"Ana Gómez","email":"ana@test.com"}'
# 201 Created, Location: /users/{id}
```

```bash
curl -X POST http://localhost:5000/users/1/addresses \
  -H 'X-API-KEY: dev-only-change-me' -H 'Content-Type: application/json' \
  -d '{"street":"Calle Falsa 123","city":"Asunción","country":"Paraguay","zipCode":"9999"}'
```

```bash
curl -X POST http://localhost:5000/users/bulk \
  -H 'X-API-KEY: dev-only-change-me' -H 'Content-Type: application/json' \
  --data @sample-data/bulk_users_test.json
# {"total":4,"created":4,"failed":0,"errors":[]}
```

El cuerpo de la carga masiva es el del enunciado (`{ "users": [ ... ] }`); `sample-data/bulk_users_test.json` le agrega `password` para mostrar que se guarda hasheada.

## Decisiones

- **MediatR 12.5.0.** Es la última versión con licencia Apache-2.0 (2025-04-01). Desde la 13 la licencia es dual y exige `cfg.LicenseKey`; fijar la 12.5.0 evita una clave y la duda legal en un banco.
- **Contraseña opcional y hasheada.** El enunciado la pide en la tabla, pero sus dos ejemplos (el `POST /users` y el JSON masivo) no la traen: si fuera obligatoria, los ejemplos del propio enunciado darían `400`. Si viene, se guarda con `PasswordHasher<T>` (PBKDF2-HMAC-SHA512, 210.000 iteraciones, lo que pide OWASP) y nunca se devuelve. La mejor opción sería Argon2id, que en .NET necesita una librería de terceros.
- **Divisas de ejemplo.** PYG con tasa 1 y USD con 7300, el ejemplo del enunciado. Son tasas de ejemplo, no cotizaciones.
- **Redondeo.** `convertedAmount` a dos decimales con `MidpointRounding.AwayFromZero` y sin ceros finales: 100 USD → `730000`, no `730000.00`.
- **CQRS con una base.** SQLite en un archivo y WAL. Dos contextos sobre el mismo archivo: el de escritura para los comandos y uno de lectura (`Mode=ReadOnly`, sin tracking) para las consultas. Al ser el mismo archivo no hay nada que sincronizar. Es la variante simple de CQRS, la que el enunciado pide («Patrón CQRS (Commands/Queries)», carpetas `Commands`/`Queries` y un único `AppDbContext`): *Microsoft, .NET Microservices v7.0, p. 200* la describe como «the simplest CQRS approach, which consists of just separating the queries from the commands», con un modelo por lado, «not necessarily a different database»; y *Millett y Tune, Patterns, Principles and Practices of DDD, p. 725* aclara que CQRS «does not prescribe frameworks, multiple databases» y que no exige consistencia eventual. La variante con base de lectura propia y sincronización por eventos (Richardson, *Microservices Patterns*, p. 233; Smith, *EF Core in Action*, p. 496) escala lecturas a costa de consistencia eventual y se evaluó y descartó (ver tabla de alternativas y [0004](docs/decisiones/0004-una-base-dos-contextos.md)). En la carga masiva el paralelo está en el hash y el guardado; la validación es secuencial porque es barata.
- **Cascada.** Una dirección es composición del usuario; al borrar el usuario se borran sus direcciones (FK con `ON DELETE CASCADE`).
- **Carga masiva.** Síncrona (la respuesta trae cuántos se crearon y cuáles fallaron), con `Parallel.ForEachAsync`, un `DbContext` de la fábrica por ítem y resultado por ítem. Topes configurables en la sección `Bulk` de `appsettings.json`: cuerpo 5 MB (`413`), 1.000 ítems (`400`) y una carga a la vez (`429`). Los emails repetidos dentro del lote y los que ya existen van a fallidos; el índice único del email es la última garantía.
- **Contrato.** Se comparó el `openapi/v1.json` generado con el `contract/openapi.yaml` del padre (2026-12-02): coinciden las rutas y los métodos, salvo `/health`, que el health check no publica. El documento generado describe los cuerpos con esquemas, pero no declara los códigos de estado: todos figuran como `200`. Para las respuestas, la referencia es el contrato.
- **API key.** La de prueba va en `appsettings.json`; la real, por `ApiKey__Value`; comparación en tiempo constante.

## Qué quedó hecho

- Usuarios (U1–U5): CRUD, filtro por `isActive`, validación y Problem Details.
- Direcciones (D1–D4): alta, listado, modificación y borrado, con cascada.
- Divisas (C1–C3): listar, crear y convertir con `Task.WhenAll`.
- Carga masiva: `POST /users/bulk` con resultado por ítem.
- Tests de integración: 10/10 sobre SQLite temporal.
- Compose con un servicio, health con `MapHealthChecks` y CI en GitHub Actions.

## Qué falta

- **`413` y `429`:** cubiertos por prueba manual, no por los tests de integración (el `TestServer` no aplica el límite de Kestrel ni reproduce la concurrencia real).

## Alternativas evaluadas

Lo que se consideró y no se hizo, con el motivo. Las decisiones tomadas están en [docs/decisiones/](docs/decisiones/).

| Alternativa | Qué aporta | Por qué no está |
|---|---|---|
| **Carga masiva asíncrona:** `202` con un id, tabla de pedidos e ítems, un `BackgroundService` con `Channel` y `GET /users/bulk/{id}` | No bloquea la request y aguanta lotes grandes y picos | El enunciado pide el resultado en la respuesta; a esta escala el worker agrega tabla, estados y una consulta más. Es el siguiente paso si los lotes crecen |
| **`207 Multi-Status`** | Resultado por ítem con semántica HTTP | Viene de WebDAV y poca gente lo espera; el `200` con resumen se lee mejor |
| **Streaming (NDJSON o procesar a medida que llega)** | Menos memoria con lotes enormes | El cliente y el contrato se complican, y el enunciado manda un JSON único |
| **Un solo `SaveChanges` para todo el lote** | Atomicidad: entra todo o no entra nada | Se perdería el resultado por ítem que pide el enunciado, y un solo error obligaría a reintentar todo |
| **Cola externa (RabbitMQ, SQS)** | Desacople y reintentos entre procesos | Infraestructura que la POC no tiene; el worker en proceso alcanza |
| **Clave de idempotencia** (`Idempotency-Key`) | Reintentos seguros sin duplicar usuarios | No lo pide el enunciado; el índice único del email ya evita duplicados |
| **CQRS con base de lectura propia** | Escalar lecturas sin tocar la escritura | Consistencia eventual y sincronización; con una sola base no hay nada que sincronizar (ver [0004](docs/decisiones/0004-una-base-dos-contextos.md)) |
| **Motor con bloqueo por fila** (PostgreSQL, SQL Server) | Escrituras concurrentes de verdad | El enunciado fija SQLite; migrar cambia el stack y el despliegue |

## Documentación

- [docs/decisiones/](docs/decisiones/): un registro por decisión de diseño, con las alternativas y el porqué.
- [docs/cqrs.md](docs/cqrs.md): cómo viaja un comando y una consulta por MediatR hasta la base.
- [docs/carga-masiva.md](docs/carga-masiva.md): cómo funciona `POST /users/bulk`, sus topes y sus límites.
- [docs/mejoras-carga-masiva.md](docs/mejoras-carga-masiva.md): la propuesta de evolución de la carga masiva, con referencias.
- [docs/backlog.md](docs/backlog.md) y [docs/plans/](docs/plans/): las historias hechas y el plan de cada una.
- [docs/README.md](docs/README.md): el índice de la carpeta.

## Estructura

```
src/Domain/            entidades
src/Application/       comandos, consultas y validadores; AppDbContext y migraciones
src/Infrastructure/    siembra y puesta a punto de la base
src/Api/               endpoints, filtro de la API key y Program.cs
tests/Api.Tests/       tests de integración (xUnit v3)
sample-data/           JSON de prueba de la carga masiva
docs/                  backlog, planes, decisiones, CQRS y carga masiva
```
