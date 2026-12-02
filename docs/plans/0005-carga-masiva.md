# Plan — 0005: Carga masiva de usuarios

- **Historia:** como cliente quiero crear muchos usuarios en un solo pedido y saber cuáles fallaron y por qué.
- **Rama:** `feat/0005-add-bulk-users`, desde `main` (7ed5eb9).
- **Estado:** aprobado el 2026-12-02; PR [#8](https://github.com/gerardo-lopez-dev/users-currency-csharp-cqrs/pull/8).

## Decisiones ya tomadas

- Topes (2026-12-02): cuerpo 5 MB (`413`), 1.000 ítems (`400`) y una carga a la vez (`429` al segundo); los tres configurables. Ficha, pregunta 2; resumen §5.
- Respuesta `200` con `{ total, created, failed, errors: [{ index, email, reason }] }`, según el contrato.
- Se valida todo el lote antes de escribir. Los emails se normalizan; los repetidos dentro del lote y los que ya existen en la base van a `errors` sin tocar la base.
- Un `DbContext` por ítem desde `IDbContextFactory`, un `SaveChanges` por ítem y un `try/catch` por ítem.
- `password` es opcional; si viene, `PasswordHasher<User>` (210.000 iteraciones) y nunca se devuelve.
- El contrato pide Problem Details en `400`, `401`, `413` y `429`.

## Qué se hace

1. **Envelope:** `users` vacío o más de `Bulk:MaxItems` → `400`; cuerpo mayor que `Bulk:MaxBodyBytes` → `413` (Kestrel, traducido a Problem Details); segunda carga simultánea → `429` (rate limiter con `RejectionStatusCode = 429` y `OnRejected` con Problem Details); sin API key → `401`.
2. **Validación por ítem:** se reutiliza `CreateUserValidator` (nombre, email y contraseña) sobre cada ítem; los inválidos se informan con su motivo y no llegan a la base.
3. **Duplicados:** emails normalizados (`Trim().ToLowerInvariant()`); el segundo email repetido dentro del lote falla con «Email repetido dentro del lote»; los que ya existen en la base se buscan con una sola consulta y fallan con «Ya existe un usuario con el email {email}».
4. **Escritura en paralelo:** `Parallel.ForEachAsync` con `MaxDegreeOfParallelism = Environment.ProcessorCount`; cada ítem con su contexto y su `SaveChanges`; el resultado va por índice en un arreglo, sin contadores compartidos.
5. **Respuesta:** `total`, `created`, `failed` y `errors` con `index`, `email` y `reason`; `200` aunque haya fallidos.
6. **JSON de prueba:** `sample-data/bulk_users_test.json` con el cuerpo del enunciado y contraseña (pregunta 7).

## Archivos

| Archivo | Cambio |
|---|---|
| `src/Application/Users/BulkOptions.cs` | topes (`MaxBodyBytes`, `MaxItems`, `MaxConcurrentRequests`) |
| `src/Application/Users/Commands/BulkCreateUsers/BulkCreateUsers.cs` | comando, ítem, resultado, handler y validador del envelope |
| `src/Api/Contracts/UserContracts.cs` | `BulkCreateUsersRequest` |
| `src/Api/Endpoints/UserEndpoints.cs` | `POST /users/bulk` y `RequireRateLimiting("bulk")` |
| `src/Api/Program.cs` | `Configure<BulkOptions>`, límite de Kestrel, rate limiter con `429` y `UseRateLimiter` |
| `src/Api/Errors/GlobalExceptionHandler.cs` | `BadHttpRequestException` (`400`/`413`) a Problem Details |
| `src/Api/appsettings.json` | sección `Bulk` con los valores por omisión |
| `sample-data/bulk_users_test.json` | los 4 usuarios del enunciado con contraseña |
| `docs/backlog.md` | 0005 `En curso`, con enlace al plan |
| `docs/plans/0005-carga-masiva.md` | este plan |

## Commits

1. `docs: add plan for story 0005 and set it in progress`
2. `feat(application): add bulk create users command`
3. `feat(api): expose bulk users endpoint with limits`
4. `chore: add bulk users sample payload`
5. `docs: close story 0005 in the backlog` — con el enlace al PR.

## Cómo se prueba

- `dotnet build` sin warnings y `dotnet test` en verde (1/1; los de integración son la 0006).
- Con la API en Development y `X-API-KEY: dev-only-change-me`:
  - `sample-data/bulk_users_test.json` → `200`, `total` 4, `created` 4, `failed` 0; la contraseña no aparece en la respuesta y en la base queda hasheada.
  - Repetir el mismo JSON → `200`, `created` 0, `failed` 4 con «Ya existe…».
  - Dos emails iguales en un lote → uno creado y el otro en `errors` con «Email repetido…».
  - 1.001 ítems → `400`; cuerpo de más de 5 MB → `413`; dos cargas simultáneas → una `200` y otra `429`; sin clave → `401`; JSON roto → `400`.
- La base de prueba se borra al terminar; `users-currency.db` está en `.gitignore`.

## Desvíos

- El `413` no lo traduce nuestro handler: Kestrel ya responde con Problem Details propio (`type`, `title`, `status`). El caso `413` de `GlobalExceptionHandler` queda como respaldo; el `400` de JSON roto sí lo usa.
