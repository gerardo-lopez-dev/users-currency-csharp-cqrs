# Backlog

Lo que falta de este repo y lo que ya se hizo. Cómo se trabaja cada historia está en [AGENTS.md](../AGENTS.md); el qué y el porqué de las decisiones, en la ficha y el resumen del padre.

## Cómo se usa

- **Orden:** las historias `Pendiente` se hacen en el orden en que aparecen.
- **Estados:** `Pendiente`, `En curso`, `Hecho`.
- **Número:** una historia pendiente no lleva número. Al empezar se le da el siguiente `NNNN`, que es el de la rama (`<tipo>/NNNN-<verbo>-<tema>`), y se marca `En curso`.
- **Cierre:** en el último commit de la rama, la historia pasa a `Hecho` con el enlace al PR. El merge lo hace la persona después.
- **Tipos:** `Usuario` (lo que ve quien usa la API) o `Técnica` (infraestructura, tests, documentación).

## Hecho

| NNNN | Historia | PR | Rama |
|---|---|---|---|
| 0001 | Usuarios: CRUD, API key, validación y Problem Details | [#1](https://github.com/gerardo-lopez-dev/users-currency-csharp-cqrs/pull/1) | `feat/users-crud` (anterior a esta convención) |
| 0002 | Direcciones: CRUD con borrado en cascada | [#3](https://github.com/gerardo-lopez-dev/users-currency-csharp-cqrs/pull/3), que reemplaza al #2 | `feat/0002-add-addresses` |
| 0003 | Reglas de ramas y backlog | [#4](https://github.com/gerardo-lopez-dev/users-currency-csharp-cqrs/pull/4) | `docs/0003-add-branch-workflow` |
| 0004 | Divisas y conversión ([plan](plans/0004-divisas-y-conversion.md)) | [#7](https://github.com/gerardo-lopez-dev/users-currency-csharp-cqrs/pull/7) | `feat/0004-add-currencies` |

## En curso

### 0005. Carga masiva de usuarios

- **Tipo:** `Usuario`
- **Historia:** como cliente quiero crear muchos usuarios en un solo pedido y saber cuáles fallaron y por qué.
- **Alcance:** `POST /users/bulk` con `{ "users": [ ... ] }`, `Parallel.ForEachAsync`, resultado por ítem, topes de cuerpo, cantidad y concurrencia (`400`/`413`/`429`) y `sample-data/bulk_users_test.json` con contraseña.
- **Criterios:** obligatorio del enunciado. Topes decididos el 2026-12-02: 5 MB (`413`), 1.000 ítems (`400`) y una carga a la vez (`429`); configurables.
- **Plan:** [`plans/0005-carga-masiva.md`](plans/0005-carga-masiva.md).
- **Estado:** `En curso`, en `feat/0005-add-bulk-users`.

### 0006. Tests de integración

- **Tipo:** `Técnica`
- **Historia:** como desarrollador quiero tests de integración sobre SQLite en un archivo temporal para que los tres obligatorios, el `401`, los errores, la cascada y el arranque sin la clave de prueba no dependan de una prueba manual.
- **Alcance:** `WebApplicationFactory` con base temporal; 6 a 8 tests: usuarios, direcciones con cascada, divisas y conversión, carga masiva, `401`, `400`/`404`/`409`, y arranque fuera de Development con la clave de prueba.
- **Estado:** `Pendiente`

### 0007. README de entrega

- **Tipo:** `Técnica`
- **Historia:** como evaluador quiero un README que me diga cómo correr la API, con qué clave, cómo se crea la base y qué quedó hecho y qué no, sin leer el código.
- **Alcance:** versiones y decisiones (MediatR 12.5.0 y su licencia, contraseña opcional y hasheada, tasas de ejemplo, redondeo, CQRS con una base, cascada), comandos, ejemplos con `curl`, `sample-data/`, y la lista de lo que falta.
- **Estado:** `Pendiente`

### 0008. Compose, health real y CI

- **Tipo:** `Técnica`
- **Historia:** como evaluador quiero levantar la API sin el SDK de .NET y ver que el CI corre el build y los tests.
- **Alcance:** `Dockerfile`, `compose.yaml` con volumen para el archivo SQLite y la API key por `.env`, `/health` con `MapHealthChecks` y healthcheck del contenedor, y GitHub Actions con `dotnet build` y `dotnet test`.
- **Estado:** `Pendiente`. Va último: si el plazo aprieta, queda como excepción escrita.

## Decisiones abiertas

- Acceso de los evaluadores: al entregar.
