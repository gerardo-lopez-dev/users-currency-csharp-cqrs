# Plan — 0006: Tests de integración

- **Historia:** como desarrollador quiero tests de integración sobre SQLite en un archivo temporal para que los tres obligatorios, el `401`, los errores, la cascada y el arranque sin la clave de prueba no dependan de una prueba manual.
- **Rama:** `test/0006-add-integration-tests`, desde `main` (5c245f2).
- **Estado:** aprobado el 2026-12-02; PR [#9](https://github.com/gerardo-lopez-dev/users-currency-csharp-cqrs/pull/9).

## Decisiones ya tomadas

- xUnit v3 y `WebApplicationFactory<Program>` (ya están en `tests/Api.Tests`); base SQLite real en un archivo temporal, sin Testcontainers (ficha, pregunta 12).
- 6 a 8 tests de integración sobre los obligatorios, el `401`, los errores, la cascada y el arranque fuera de Development con la clave de prueba.
- El `413` y el `429` **no** se prueban acá: el primero lo aplica Kestrel y `TestServer` no lo reproduce; el segundo depende de concurrencia real. Quedan cubiertos por la prueba manual de 0005.

## Qué se hace

1. **Fábrica con base temporal.** `ApiFactory : WebApplicationFactory<Program>` crea un archivo SQLite único por instancia. Como `Program` lee la cadena de conexión antes de `builder.Build()`, el override va por servicios: en `ConfigureWebHost` se reemplazan `IDbContextFactory<AppDbContext>` y `AppReadDbContextFactory` por los que apuntan al archivo temporal, con `DatabaseSeeder.Configure`. En Development el arranque migra y siembra; al disponer se borran `.db`, `-wal` y `-shm`.
2. **Ocho tests nuevos:**
   - **Usuarios:** alta `201` con `Location`, lectura, listado, modificación, borrado `204` y `404` después.
   - **Direcciones:** alta, listado y cascada: al borrar el usuario no quedan direcciones en la base.
   - **Divisas:** siembra de PYG y USD, alta `201` con `Location` y `409` si se repite.
   - **Conversión:** 100 USD → PYG `730000`; 730000 PYG → USD `100`; 1234 PYG → USD `0.17`; `404` por moneda inexistente y `400` por monto cero.
   - **Carga masiva válida:** los 4 del JSON → `200` con 4 creados; la contraseña queda hasheada y no se devuelve.
   - **Carga masiva con fallos:** repetido en el lote, existente en la base e inválido → `200` con sus motivos; `users` vacío → `400`.
   - **Seguridad:** sin clave y con clave incorrecta `401`; `/health` sin clave `200`.
   - **Arranque:** fuera de Development con la clave de prueba, crear el host falla.
3. **Refactor mínimo:** `ApiFactory` sale de `HealthTests.cs` a su archivo y pasa a usar la base temporal; el test de health queda igual.

## Archivos

| Archivo | Cambio |
|---|---|
| `tests/Api.Tests/ApiFactory.cs` | fábrica con base temporal (nuevo) |
| `tests/Api.Tests/HealthTests.cs` | usa la fábrica nueva |
| `tests/Api.Tests/UsersTests.cs` | CRUD y `404` |
| `tests/Api.Tests/AddressesTests.cs` | alta y cascada |
| `tests/Api.Tests/CurrenciesTests.cs` | siembra, alta y `409` |
| `tests/Api.Tests/CurrencyConversionTests.cs` | conversión, `404` y `400` |
| `tests/Api.Tests/BulkTests.cs` | lote válido, fallos y contraseña |
| `tests/Api.Tests/SecurityTests.cs` | `401` y `/health` |
| `tests/Api.Tests/StartupTests.cs` | arranque fuera de Development |
| `docs/backlog.md` | 0006 `En curso`, enlace al plan y encabezado `Pendiente` que faltaba |
| `docs/plans/0006-tests-de-integracion.md` | este plan |

## Commits

1. `docs: add plan for story 0006 and set it in progress`
2. `test: add temp database factory for integration tests`
3. `test: cover users and addresses`
4. `test: cover currencies and conversion`
5. `test: cover bulk and security`
6. `test: cover production startup without the dev key`
7. `docs: close story 0006 in the backlog` — con el enlace al PR.

## Cómo se prueba

- `dotnet build` sin warnings y `dotnet test` en verde (10/10: los 9 nuevos más health).
- Cada test usa su propio archivo temporal; no toca `users-currency.db` ni deja archivos en el repo.

## Preguntas abiertas

Ninguna.
