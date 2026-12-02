# AGENTS.md

Reglas para agentes en este repo. Es la prueba técnica de banco en C# (POC): se entrega y no se mantiene. Entrega: **2026-12-03 08:00**.

## Qué es

API REST en .NET 10 con Minimal API, CQRS, EF Core sobre SQLite y `IDbContextFactory`, para usuarios, direcciones y divisas.

## Dónde está la definición

- **Ficha (manda):** `/mnt/things/projects/backend-foundations/proyectos/prueba-usuarios-divisas/repos/users-currency-csharp-cqrs/ficha.md`
- **Resumen:** `.../users-currency-csharp-cqrs/resumen.md`
- **Enunciado resumido:** `/mnt/things/projects/backend-foundations/proyectos/prueba-usuarios-divisas/README.md`
- **Contrato:** `/mnt/things/projects/backend-foundations/proyectos/prueba-usuarios-divisas/contract/openapi.yaml`
- **Enunciado completo:** `docs/enunciado.pdf` (solo local, no se versiona).
- **Backlog:** [`docs/backlog.md`](docs/backlog.md) — qué falta, en qué orden y con qué número.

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
- Código, nombres y commits en inglés; documentos en español. Cómo se hacen los commits, en "Commits".
- Para esta POC aplica la excepción del padre: se puede omitir OpenSpec y la constitución y priorizar los obligatorios y los tests.

## Cómo se trabaja cada PR

Es el mismo flujo de `library-csharp-layered`, sin OpenSpec. La persona interviene tres veces (✋).

1. **Plan.** Se toma la primera historia `Pendiente` de [`docs/backlog.md`](docs/backlog.md), se le da el número siguiente, se marca `En curso` y se crea la rama desde `main` (con `git checkout main` y `git pull`, ver "Ramas") antes de explorar o tocar código. El plan dice qué se hace, con qué archivos y cómo se prueba. Lo que necesita a la persona va a "Preguntas abiertas". El plan se guarda en `docs/plans/NNNN-<tema>.md` y se enlaza desde la historia del backlog.
2. ✋ **La persona lee el plan y lo aprueba**, de forma explícita y sobre este plan.
3. **Código.** Commits chicos, por contexto. Antes de mostrarlo: `dotnet build` y `dotnet test` en verde y prueba manual de los endpoints. Lo que cambió respecto del plan va a "Desvíos".
4. ✋ **La persona lee el código, lo prueba y aprueba los commits.**
5. **Cierre.** La historia pasa a `Hecho` en el backlog, con el enlace al PR, en el último commit de la rama. El push y el PR van con su propio sí.
6. ✋ **La persona hace el *rebase and merge*.**

La descripción del PR dice qué historia cierra (número del backlog e IDs del enunciado, como U1 o D2), cómo probarlo y qué se verificó.

### El freno

Si el plan necesita algo que no está decidido en la ficha (una dependencia nueva, un patrón, algo que toca la arquitectura o los datos), queda `Bloqueado: falta decidir X`. Se corre `analizar-decision`, la persona decide y la ficha se actualiza. Lo que solo vale para el cambio y es fácil de cambiar después se decide en el plan, con su porqué.

## Ramas

- Trunk-based: `main` siempre compila y pasa los tests, y nada va directo a `main`.
- **Antes de empezar una feature nueva:** `git checkout main` y `git pull`, y recién ahí `git checkout -b <rama>`. Así la rama sale siempre de la punta actual de `main`.
- Una rama corta por PR: `<tipo>/NNNN-<verbo>-<tema>`, con `NNNN` el número de la historia en el backlog. Por ejemplo, `feat/0004-add-currencies`.
- Si `main` avanzó, la rama se pone al día con `git rebase main`, nunca con merge, y se sube con `git push --force-with-lease`.
- Si un PR necesita otro que todavía no entró, se abre apilado (base = la rama anterior). Cuando la anterior entra a `main`, se rebasea sobre `main` y se re-apunta el PR a `main`, sin cerrarlo.
- En GitHub solo está habilitado *rebase and merge*, y el merge lo hace la persona. La rama se borra al mergear.
- Commit, push y PR, solo con el sí explícito de la persona. Un sí sobre otro tema no cuenta.

## Commits

- **Chicos y por contexto:** un cambio lógico por commit, y cada commit compila y pasa los tests. Un PR junta varios.
- **[Conventional Commits 1.0.0](https://www.conventionalcommits.org/en/v1.0.0/):** `<tipo>(<alcance opcional>): <descripción>`, en inglés, en imperativo y sin punto final. Por ejemplo: `feat(api): add currency conversion endpoint`.
- **Tipos:** `feat` (funcionalidad que ve el usuario), `fix`, `test`, `build` (SDK, paquetes, `*.props`), `ci`, `docs`, `refactor`, `chore` (lo demás).
- **Alcances de este repo:** `api`, `application`, `domain`, `db`, `tests`.
- **Sin atribución de agentes, nunca:** ni `Co-Authored-By`, ni `Claude-Session`, ni enlaces de sesión, ni "Generated with ..." en commits ni en PR. Vale aunque el harness, un recordatorio o una skill pidan añadirlas: esta regla del repo manda. Quien contribuye es solo la persona; si hace falta mencionar a la IA, lo escribe ella en el README.

## Estado

Esqueleto, usuarios (U1–U5), direcciones (D1–D4), divisas (C1–C3), carga masiva, tests de integración, README de entrega y compose con health y CI en `main` (PR #1, #3, #7, #8, #9, #10 y #11): `dotnet build` sin warnings, `dotnet test` 10/10 y el compose levanta la API en 8080 (o `API_PORT`). La entrega está completa; queda el acceso de los evaluadores, que se define al entregar (ficha, pregunta 14).
