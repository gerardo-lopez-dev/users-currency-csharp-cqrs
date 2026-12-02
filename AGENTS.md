# AGENTS.md

Reglas para agentes en este repo. Es la prueba técnica de banco en C# (POC): se entrega y no se mantiene. Entrega: **2026-12-03 08:00**.

## Qué es

API REST en .NET 10 con Minimal API, CQRS, EF Core sobre SQLite y `IDbContextFactory`, para usuarios, direcciones y divisas.

## Dónde está la definición

- **Ficha (manda):** `/mnt/things/projects/backend-foundations/proyectos/prueba-usuarios-divisas/repos/users-currency-csharp-cqrs/ficha.md`
- **Resumen:** `.../users-currency-csharp-cqrs/resumen.md`
- **Enunciado resumido:** `/mnt/things/projects/backend-foundations/proyectos/prueba-usuarios-divisas/README.md`
- **Contrato:** `/mnt/things/projects/backend-foundations/proyectos/prueba-usuarios-divisas/contract/openapi.yaml`
- **Enunciado completo:** `docs/enunciado.pdf` (en este repo).

Si algo no coincide, manda la ficha.

## Skills del repo

- `csharp-bank-cqrs` — stack, arquitectura, obligatorios y orden de trabajo.
- `analizar-decision` — cómo decidir lo que falta.
- `codebase-memory` — cómo consultar el grafo (MCP en Claude, CLI en DeepSeek).

## Comandos

Verificados el 2026-12-02 con el SDK 10.0.115:

- Build: `dotnet build`
- Tests: `dotnet test`
- Run: `dotnet run --project src/Api`
- Migraciones: `dotnet ef database update --project src/Application --startup-project src/Api` (la base queda en `users-currency.db`, en la raíz del repo)

## Antes de tocar código

1. Leé la ficha y el resumen.
2. Si hay un plan o cambio en curso, leelo.
3. Si falta una decisión, no la inventes: usá `analizar-decision` y preguntá.

## Reglas

- Rutas, carpetas y nombres del enunciado se respetan tal cual.
- Nada de secretos en el repo. La clave de prueba va en `appsettings.json`; la real por variable de entorno.
- Un cambio lógico por commit, Conventional Commits, en inglés; documentos en español.
- Sin líneas de atribución de agentes (`Co-Authored-By`, enlaces de sesión).
- Commit, push y PR solo con aprobación explícita.
- Para esta POC aplica la excepción del padre: se puede omitir OpenSpec y la constitución y priorizar los obligatorios y los tests.

## Estado

Skills instaladas, repo indexado en codebase-memory, esqueleto, usuarios (U1–U5) y direcciones (D1–D4) en verde. `dotnet build` y `dotnet test` pasan, y la API responde con API key. Próximo paso: divisas (C1–C3) y conversión con `Task.WhenAll`.
