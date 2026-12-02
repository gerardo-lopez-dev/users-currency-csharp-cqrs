# 0013 — El `DbContext` en Application

## Contexto

Clean Architecture ubica el acceso a datos en `Infrastructure`: `Application` define los casos de uso y `Infrastructure` implementa la persistencia. En este repo, en cambio, `AppDbContext`, las configuraciones de EF Core, las migraciones y las fábricas viven en `Application`.

La razón es concreta: los handlers reciben `IDbContextFactory<AppDbContext>` y las migraciones se generan contra el proyecto `Application` (`dotnet ef ... --project src/Application`). Mover el contexto a `Infrastructure` obliga a que `Application` defina interfaces para el contexto y para la fábrica, y a que `Infrastructure` las implemente. Es un cambio de capas, no de comportamiento.

## Alternativas

- **Mover todo a `Infrastructure` con interfaces en `Application`:** deja las capas prolijas y el dominio sin EF Core. A cambio suma `IAppDbContext`, `IReadDbContextFactory`, sus implementaciones y el cableado de DI; para una POC que se entrega y no se mantiene, el costo no compra nada.
- **Dejar todo en `Application` y documentarlo:** menos indirección, migraciones y modelo en el mismo proyecto, y `IDbContextFactory` ya es una abstracción de EF Core. A cambio, `Application` depende de EF Core y SQLite.
- **Mover solo las migraciones:** no resuelve nada: las migraciones necesitan el modelo y el `DbContext`, y quedan lejos o duplicadas.

## Decisión

Se deja `AppDbContext`, `Configurations/`, `Migrations/`, `AppDbContextFactory` y `AppReadDbContextFactory` en `Application`. `Infrastructure` conserva lo que sí es infraestructura de arranque: `DatabaseSeeder` (siembra PYG y USD) y `DatabaseInitializer` (migraciones y WAL al arrancar en Development).

En un proyecto real, con más de un proveedor o con equipos separados, el contexto y las migraciones van a `Infrastructure`, `Application` define las interfaces y la API compone. La decisión se toma explícitamente para esta POC y no se deja a medias.

## Consecuencias

- `Application` referencia `Microsoft.EntityFrameworkCore.Sqlite` y conoce el proveedor.
- No hay una capa de abstracción para cambiar de base sin tocar `Application`; hoy no hace falta porque el enunciado fija SQLite.
- `Infrastructure` no está vacía: tiene la siembra y la puesta a punto de la base, que dependen de `Application`.
- El test de integración reemplaza `IDbContextFactory<AppDbContext>` por una base temporal sin tocar los handlers.

## Dónde se ve

- `src/Application/AppDbContext.cs`, `src/Application/Configurations/`, `src/Application/Migrations/`, `src/Application/AppDbContextFactory.cs` y `src/Application/AppReadDbContextFactory.cs`.
- `src/Infrastructure/DatabaseSeeder.cs` y `src/Infrastructure/DatabaseInitializer.cs`.
- `src/Api/Program.cs`: el registro de `AddDbContextFactory` y la composición.
