# 0004 — Una base SQLite y dos contextos

## Contexto

El enunciado fija SQLite y pide CQRS. CQRS separa el modelo de escritura del de lectura, pero no obliga a tener dos bases. Había que decidir si eso se traduce en una base o en dos.

## Alternativas

- **Dos bases** (una de escritura y una de lectura) sincronizadas por eventos: escala mejor las lecturas y agrega consistencia eventual, sincronización y una falla más.
- **Una base con un solo contexto:** lo más simple; mezcla escritura y lectura en el mismo modelo.
- **Una base con dos contextos:** uno de escritura con las entidades y uno de lectura sin tracking y solo lectura.

## Decisión

Una sola base SQLite, **WAL**, y dos fábricas:

- `IDbContextFactory<AppDbContext>` para los comandos.
- `AppReadDbContextFactory` para las consultas: conexión en `Mode=ReadOnly`, `NoTracking` y proyección directa a DTO.

## Porqué

- La mensajería y la consistencia eventual «no son esenciales para aplicar CQRS» (Millett y Tune, *Patterns, Principles and Practices of DDD*). Microsoft usa «the simplest CQRS approach»: cada lado con su modelo, «not necessarily a different database».
- Con una sola base no hay nada que sincronizar: una consulta ve lo que ya se confirmó.
- WAL permite que las lecturas no esperen a una escritura, que es lo que la carga masiva necesita.

## Consecuencias

- La escritura sigue siendo una sola conexión a la vez: SQLite bloquea el archivo, no la fila.
- Escalar lecturas con otra instancia exigiría pasar a una base con bloqueo por fila.
- El contexto de lectura necesita que el archivo y los `-wal`/`-shm` existan; por eso las migraciones corren antes, con la conexión de escritura.

## Dónde se ve

- `src/Api/Program.cs`: `AddDbContextFactory` y `AppReadDbContextFactory`.
- `src/Application/AppReadDbContextFactory.cs`: `Mode=ReadOnly` y `NoTracking`.
- `src/Infrastructure/DatabaseInitializer.cs`: `PRAGMA journal_mode=WAL`.
- `src/Application/Users/Queries/GetUsers/GetUsers.cs`: ejemplo de consulta.
- El recorrido completo, en [docs/cqrs.md](../cqrs.md).
