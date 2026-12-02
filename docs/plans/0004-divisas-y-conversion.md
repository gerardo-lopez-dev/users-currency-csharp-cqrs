# Plan — 0004: Divisas y conversión

- **Historia:** como cliente quiero listar y crear monedas y convertir un monto entre dos de ellas para comparar precios en distintas divisas (C1–C3 del enunciado).
- **Rama:** `feat/0004-add-currencies`, desde `main` (19f95d9).
- **Estado:** aprobado el 2026-12-02. El cierre (0004 → `Hecho` con el enlace al PR) va en el último commit, con el PR ya abierto y su propio sí.

## Contexto

El PR #5 (`feat: add currencies and conversion endpoint`) quedó cerrado sin merge el 2026-12-02 a las 16:21 y su rama se borró en local y en remoto. Sus cuatro commits de código siguen en el repositorio (`79d1040`, `c4f11fa`, `e31e14f`, `712c733`); el commit `be42d88`, que cerraba 0004 en el backlog con el enlace al PR #5, se descarta. El código se reaplica como base y se somete a la revisión de esta rama, siguiendo el flujo de tres intervenciones.

## Qué se hace

- `Currency` con `id`, `code` único (máx. 10, normalizado a mayúsculas), `name` (máx. 100) y `rateToBase > 0`.
- `GET /currencies`: lista ordenada por código, lectura read-only.
- `POST /currencies`: `201` con `Location: /currencies`, `409` si el código ya existe y `400` de validación.
- `POST /currency/convert`: busca las dos monedas en paralelo con `Task.WhenAll` (un contexto read-only por moneda), calcula `amount * from.RateToBase / to.RateToBase`, `404` si falta alguna y `400` si `amount <= 0`.
- `convertedAmount`: 2 decimales con `MidpointRounding.AwayFromZero` y sin ceros finales, para que 100 USD → `730000`.
- Siembra con `UseSeeding`/`UseAsyncSeeding` en el factory: PYG (tasa 1) y USD (tasa 7300); no inserta si ya hay monedas.
- Migración `AddCurrencies` (tabla `Currencies`, índice único en `Code`).

## Decisiones de este plan

1. **Siembra: solo monedas.** PYG y USD alcanzan para C1–C3; un usuario de ejemplo no lo usa nadie y agregarlo después es trivial. Si la persona lo quiere, se agrega como historia aparte.
2. **Redondeo: 2 decimales, `AwayFromZero`, sin ceros finales.** Es lo que hace legible el ejemplo del enunciado y lo que ya decía el backlog; la ficha lo dejaba `TBD`. Si el evaluador espera otra cosa, se cambia solo en `Round`.

## Archivos

| Archivo | Cambio |
|---|---|
| `src/Domain/Currency.cs` | entidad |
| `src/Application/AppDbContext.cs` | `DbSet<Currency>` |
| `src/Application/Configurations/CurrencyConfiguration.cs` | tabla, índice único y largos |
| `src/Application/Migrations/20261202182940_AddCurrencies.cs` (+ `.Designer.cs` y snapshot) | migración |
| `src/Application/Currencies/Commands/CreateCurrency/CreateCurrency.cs` | comando, handler y validador |
| `src/Application/Currencies/Queries/GetCurrencies/GetCurrencies.cs` | consulta |
| `src/Application/Currencies/CurrencyDto.cs`, `CurrencyMappings.cs` | DTO y mapeo |
| `src/Application/CurrencyConversion/ConvertCurrency.cs` | `Task.WhenAll`, validación y redondeo |
| `src/Infrastructure/DatabaseSeeder.cs` | siembra PYG/USD |
| `src/Api/Contracts/CurrencyContracts.cs` | `CreateCurrencyRequest` y `ConvertRequest` |
| `src/Api/Endpoints/CurrencyEndpoints.cs` | rutas |
| `src/Api/Program.cs` | `MapCurrencyEndpoints` y `DatabaseSeeder.Configure` |
| `docs/backlog.md` | estado de 0004 y enlace a este plan |

## Commits

1. `docs: add plan for story 0004 and fix its status`
2. `feat(db): add currency entity and currencies migration`
3. `feat(application): add currency commands and queries`
4. `feat(application): add currency conversion with parallel lookups`
5. `feat(api): expose currency endpoints and seed base currencies`
6. `docs: close story 0004 in the backlog` — al abrir el PR, con su enlace.

Cada commit compila y pasa los tests. Los cuatro de código son los del PR #5, reaplicados con `git cherry-pick`.

## Cómo se prueba

- `dotnet build` sin warnings y `dotnet test` en verde.
- Base desde cero en Development: `MigrateAsync` dispara la siembra; la base queda con PYG y USD.
- Con `X-API-KEY: dev-only-change-me`:
  - `GET /currencies` → PYG y USD.
  - `POST /currency/convert` 100 USD → PYG → `730000`; 730000 PYG → USD → `100`; 1234 PYG → USD → `0.17`; los códigos en minúscula se normalizan.
  - `POST /currencies` nueva → `201` + `Location`; repetida → `409`; `rateToBase` 0 → `400`; moneda inexistente → `404`; sin clave → `401`.

## Desvíos

- Se agregó a `AGENTS.md` la convención de que los planes viven en `docs/plans/` y se enlazan desde el backlog (pedido en la aprobación); no estaba en la tabla de archivos del plan.
