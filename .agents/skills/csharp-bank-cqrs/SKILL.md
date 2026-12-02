---
name: csharp-bank-cqrs
description: "Playbook de la prueba técnica de banco en C#: usuarios, direcciones y divisas con CQRS, Minimal API, EF Core, SQLite, IDbContextFactory y carga masiva. Usar al planificar, codificar, testear o revisar este repo. Triggers: prueba banco, bank test, users-currency, CQRS, bulk users, conversión de divisas, entrega."
---

# Prueba de banco en C# — playbook

Repo: `users-currency-csharp-cqrs`. POC de selección: se entrega y no se mantiene. Entrega: **2026-12-03 08:00**.

## Fuente de verdad

Leé esto antes de tocar código. Las rutas son absolutas de esta máquina; si el repo se mueve, actualizalas.

1. [Ficha](/mnt/things/projects/backend-foundations/proyectos/prueba-usuarios-divisas/repos/users-currency-csharp-cqrs/ficha.md) — **manda**.
2. [Resumen](/mnt/things/projects/backend-foundations/proyectos/prueba-usuarios-divisas/repos/users-currency-csharp-cqrs/resumen.md) — todo en un documento.
3. [README del proyecto](/mnt/things/projects/backend-foundations/proyectos/prueba-usuarios-divisas/README.md) — enunciado resumido.
4. [Contrato](/mnt/things/projects/backend-foundations/proyectos/prueba-usuarios-divisas/contract/openapi.yaml) — OpenAPI escrito antes del código.
5. [Enunciado completo](docs/enunciado.pdf) — PDF local, no versionado, 5 páginas.

Si el resumen y la ficha no coinciden, manda la ficha.

## Stack

| Pieza | Elegido |
|---|---|
| Lenguaje | C# 14 sobre .NET 10 (LTS); SDK 10.0.115 (`global.json`) |
| Framework | ASP.NET Core con Minimal API |
| Base | SQLite en archivo, con WAL |
| Acceso a datos | EF Core 10.0.15 con `AddDbContextFactory` |
| CQRS | MediatR 12.5.0 (última Apache-2.0; la 13 es licencia dual) |
| Validación | FluentValidation 12.2.0 |
| Documentación | OpenAPI nativo (`Microsoft.AspNetCore.OpenApi` 10.0.15) y Swagger UI (`Swashbuckle.AspNetCore.SwaggerUI` 10.0.1) |
| Tests | xUnit v3 4.0.3 + `WebApplicationFactory`, SQLite en archivo temporal |
| Entrega | dotnet CLI; `Dockerfile` y `compose.yaml` después de lo obligatorio |

## Arquitectura interna

Un proyecto por capa:

| Proyecto | Qué tiene | Depende de |
|---|---|---|
| `Domain` | Entidades | Nada |
| `Application` | Comandos, consultas y validadores en las carpetas fijas; `AppDbContext`, migraciones y fábrica de tiempo de diseño | `Domain` + EF Core |
| `Infrastructure` | Siembra y puesta a punto de la base | `Application` |
| `Api` | Endpoints, filtro de `X-API-KEY`, `Program.cs` | `Application` + `Infrastructure` |
| `tests/` | Tests de integración | `Api` |

Carpetas fijas que pide el enunciado: `Application/Users/Commands|Queries`, `Application/Addresses/Commands|Queries`, `Application/Currencies/Commands`, `Application/CurrencyConversion`.

## Obligatorios que el evaluador mira

1. **Paralelismo:** `Task.WhenAll` en la conversión de divisas y `Parallel.ForEachAsync` con máximo en la carga masiva. El nombre `Task.WhenAll` tiene que aparecer.
2. **`IDbContextFactory<AppDbContext>`:** registrado con `AddDbContextFactory`; un contexto por operación, con `await using`.
3. **Carga masiva:** `POST /users/bulk` con cuerpo `{ "users": [ ... ] }` y `sample-data/bulk_users_test.json` en el repo.

## Decisiones ya tomadas (no reabrir sin motivo)

- Una sola base SQLite, con dos contextos sobre el mismo archivo: escritura normal y lectura en `Mode=ReadOnly`, sin tracking, proyectando a DTOs.
- Carga masiva síncrona, con resultado parcial por ítem y `200`; `400` si el pedido entero es inválido, `413` por tamaño, `429` si el endpoint está lleno. Topes: cuerpo 5 MB, 1.000 ítems y una carga a la vez.
- API key: clave de prueba en `appsettings.json`; la real por `ApiKey__Value`; comparación con `CryptographicOperations.FixedTimeEquals`; `401` si falta o no coincide.
- Contraseña opcional; si viene, `PasswordHasher<T>` con 210.000 iteraciones; nunca se devuelve.
- Borrado de usuario en cascada; sin borrado lógico.
- Problem Details; `400` para validación, `201` con `Location` al crear, `200` al modificar/convertir, `204` al borrar.
- Migraciones al arrancar solo en Development; siembra con `UseSeeding`; PYG (tasa 1) y USD (tasa 7300 de ejemplo).
- Rutas `/currencies` y `/currency/convert` tal cual el enunciado.
- Tests: 10 de integración sobre los tres obligatorios, el `401`, los errores, la cascada y el arranque con la clave de prueba fuera de Development.

## Decisiones cerradas (2026-12-02)

- Versiones: SDK 10.0.115, MediatR 12.5.0, FluentValidation 12.2.0, EF Core 10.0.15 y xUnit v3 4.0.3.
- Topes de la carga masiva: cuerpo 5 MB (`413`), 1.000 ítems (`400`) y una carga a la vez (`429`).
- Redondeo de `convertedAmount`: dos decimales con `MidpointRounding.AwayFromZero` y sin ceros finales.
- Siembra: PYG (tasa 1) y USD (tasa 7300); sin usuario de ejemplo.
- Acceso de los evaluadores: el repo es público (ficha, pregunta 14).
- Estado: la entrega está completa; no queda nada abierto.

## Orden de trabajo

1. Esqueleto: solución, cuatro proyectos, tests, `global.json`, versiones centralizadas, CSharpier.
2. Usuarios: CRUD, API key, FluentValidation, Problem Details.
3. Direcciones y divisas: CRUD de direcciones, monedas y conversión con `Task.WhenAll`.
4. Carga masiva: fábrica, `Parallel.ForEachAsync`, resultado parcial y JSON de prueba.
5. Tests + README de entrega + comparación con el contrato.
6. `compose`, `/health` y CI solo si alcanza el tiempo.

## Reglas

- Respetá rutas, carpetas y nombres del enunciado. No los "corrijas".
- No inventes decisiones: si falta algo, usá la skill `analizar-decision` y preguntá.
- Nada de secretos en el repo. La clave real va por variable de entorno.
- Documentos en español; código, nombres y commits en inglés.
- Conventional Commits, un cambio lógico por commit, sin líneas de atribución de agentes.
- Commit, push y PR solo con aprobación explícita.
- Para esta POC aplica la excepción del padre: se puede omitir OpenSpec y la constitución, y priorizar los obligatorios y los tests.

## Estado actual

Repo completo y en verde: usuarios (U1–U5), direcciones (D1–D4), divisas (C1–C3), carga masiva, tests de integración (10/10), README de entrega, compose con health y CI. `dotnet build` sin warnings y `dotnet test` 10/10. La entrega está completa; no queda nada abierto (repo público, ficha pregunta 14).
