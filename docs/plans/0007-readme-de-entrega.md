# Plan — 0007: README de entrega

- **Historia:** como evaluador quiero un README que me diga cómo correr la API, con qué clave, cómo se crea la base y qué quedó hecho y qué no, sin leer el código.
- **Rama:** `docs/0007-add-readme`, desde `main` (9f0bdb8).
- **Estado:** aprobado el 2026-12-02; PR [#10](https://github.com/gerardo-lopez-dev/users-currency-csharp-cqrs/pull/10).

## Qué se hace

Un `README.md` en la raíz, en español, pensado para quien evalúa sin leer el código:

1. **Qué es y stack:** API REST en .NET 10, Minimal API, CQRS con MediatR, EF Core sobre SQLite e `IDbContextFactory`.
2. **Requisitos:** SDK 10.0.115 (`global.json`) y `dotnet-ef` 10.0.15 (`dotnet-tools.json`).
3. **Cómo correr:** `dotnet build`, `dotnet test` (10/10) y `ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/Api`. En Development la base `users-currency.db` se crea sola con `MigrateAsync` y siembra PYG y USD; fuera de Development, `dotnet ef database update`. Swagger en `/swagger` y el documento en `/openapi/v1.json`.
4. **Clave:** `dev-only-change-me` en `appsettings.json`; fuera de Development la app no arranca con esa clave y la real entra por `ApiKey__Value`.
5. **Endpoints y ejemplos `curl`:** usuarios, direcciones, divisas, conversión, carga masiva (con `sample-data/bulk_users_test.json`), `/health` y el `401` sin clave.
6. **Decisiones y porqué:** MediatR 12.5.0 (última Apache-2.0; la 13 es licencia dual), contraseña opcional y hasheada (PBKDF2-HMAC-SHA512, 210.000 iteraciones), tasas de ejemplo (PYG 1, USD 7300), redondeo a 2 decimales `AwayFromZero` sin ceros finales, CQRS con una base y dos contextos, cascada, Problem Details, topes de la carga masiva (5 MB `413`, 1.000 ítems `400`, una carga a la vez `429`) y `401`.
7. **Qué quedó hecho y qué falta:** usuarios, direcciones, divisas, conversión, carga masiva y tests; falta compose/CI (0008, posible excepción escrita), el `413`/`429` quedan en prueba manual, el acceso de los evaluadores se define al entregar y la comparación del contrato contra el documento generado.
8. **Estructura del repo:** `src/`, `tests/`, `sample-data/` y `docs/`.

## Archivos

| Archivo | Cambio |
|---|---|
| `README.md` | el documento de entrega (nuevo) |
| `docs/backlog.md` | 0007 `En curso` con enlace al plan |
| `docs/plans/0007-readme-de-entrega.md` | este plan |
| `AGENTS.md` | `Estado` al cerrar (README en `main`, próximo paso 0008) |

## Commits

1. `docs: add plan for story 0007 and set it in progress`
2. `docs: add delivery readme`
3. `docs: close story 0007 in the backlog` — con el enlace al PR.

## Cómo se prueba

- Seguir el README como si fuera la primera vez: build, tests, arranque y cada `curl` con la clave de prueba, comprobando que las respuestas son las que documenta.
- Confirmar que la lista de lo que falta coincide con el backlog.
- Revisar que no haya secretos reales ni rutas absolutas de esta máquina.

## Preguntas abiertas

Ninguna.
