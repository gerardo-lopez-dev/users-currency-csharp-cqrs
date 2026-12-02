# Backlog

Lo que falta de este repo y lo que ya se hizo. Cómo se trabaja cada historia está en [AGENTS.md](../AGENTS.md); el qué y el porqué de las decisiones, en la ficha y el resumen del padre.

## Cómo se usa

- **Orden:** las historias `Pendiente` se hacen en el orden en que aparecen.
- **Estados:** `Pendiente`, `En curso`, `Hecho`.
- **Número:** una historia pendiente no lleva número. Al empezar se le da el siguiente `NNNN`, que es el de la rama (`<tipo>/NNNN-<verbo>-<tema>`), y se marca `En curso`.
- **Cierre:** el PR se anota en la fila de la historia, y pasa a `Hecho` cuando entra a `main`.
- **Tipos:** `Usuario` (lo que ve quien usa la API) o `Técnica` (infraestructura, tests, documentación).

## Hecho

| NNNN | Historia | PR | Rama |
|---|---|---|---|
| 0001 | Usuarios: CRUD, API key, validación y Problem Details | [#1](https://github.com/gerardo-lopez-dev/users-currency-csharp-cqrs/pull/1) | `feat/users-crud` (anterior a esta convención) |
| 0002 | Direcciones: CRUD con borrado en cascada | [#3](https://github.com/gerardo-lopez-dev/users-currency-csharp-cqrs/pull/3), que reemplaza al #2 | `feat/0002-add-addresses` |

## Pendiente

### 0003. Reglas de ramas y backlog

- **Tipo:** `Técnica`
- **Historia:** como desarrollador quiero la forma de trabajar las ramas escrita y un backlog con números para que cada PR tenga un nombre predecible y el estado no viva en la cabeza de nadie.
- **Alcance:** `docs/backlog.md`; sección "Ramas" y "Cómo se trabaja cada PR" en `AGENTS.md`; GitHub con *rebase and merge* como única forma de mergear y borrado de la rama al mergear.
- **Criterios:** ADR 0012, 0016 y 0019 del padre (`backend-foundations`), y el `AGENTS.md` de `library-csharp-layered`.
- **Estado:** `En curso`

### 0004. Divisas y conversión

- **Tipo:** `Usuario`
- **Historia:** como cliente quiero listar y crear monedas y convertir un monto entre dos de ellas para comparar precios en distintas divisas.
- **Alcance:** `Currency` con `code` único, `name` y `rateToBase > 0`; migración `AddCurrencies`; `GET` y `POST /currencies`; `POST /currency/convert` con las dos monedas buscadas en paralelo (`Task.WhenAll`); siembra de PYG (tasa 1) y USD (tasa 7300) por `UseSeeding`/`UseAsyncSeeding`.
- **Criterios:** C1 a C3 del enunciado. `convertedAmount` se redondea a dos decimales con `MidpointRounding.AwayFromZero` y sin ceros finales, para que el ejemplo 100 USD → 730000 PYG salga como `730000`.
- **Decisiones:** ficha, preguntas 9 y 18.
- **Estado:** `Pendiente`. El código está escrito y probado a mano, pero todavía sin rama ni commit: espera el merge del 0002.

### 0005. Carga masiva de usuarios

- **Tipo:** `Usuario`
- **Historia:** como cliente quiero crear muchos usuarios en un solo pedido y saber cuáles fallaron y por qué.
- **Alcance:** `POST /users/bulk` con `{ "users": [ ... ] }`, `Parallel.ForEachAsync`, resultado por ítem, topes de tamaño, cantidad y concurrencia (`400`/`413`/`429`), y `sample-data/bulk_users_test.json` con contraseña.
- **Criterios:** obligatorio del enunciado. Los topes y el límite de concurrencia están `TBD` en la ficha.
- **Estado:** `Pendiente`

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

- Topes de la carga masiva (0005): tamaño del cuerpo, cantidad de ítems y concurrencia.
- Si la siembra crea un usuario de ejemplo con dirección (0004).
- Acceso de los evaluadores: al entregar.
