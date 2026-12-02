# CQRS en este repo

Cómo viaja un pedido desde el endpoint hasta la base y por qué hay dos contextos sobre el mismo archivo. Las decisiones detrás de esto están en [0004](decisiones/0004-una-base-dos-contextos.md).

## Las piezas

| Pieza | Rol |
|---|---|
| Endpoints (`src/Api/Endpoints`) | Reciben el HTTP, arman el mensaje y llaman a `IMediator.Send`. |
| MediatR | Despacha el mensaje al handler que corresponde. |
| `ValidationBehavior<,>` | Corre los validadores de FluentValidation antes del handler. |
| Handlers (`src/Application`) | Ejecutan el caso de uso y devuelven un DTO. |
| `IDbContextFactory<AppDbContext>` | Fábrica del contexto de **escritura**. |
| `AppReadDbContextFactory` | Fábrica del contexto de **lectura** (`Mode=ReadOnly`, sin tracking). |

Registro en `src/Api/Program.cs`:

- `AddDbContextFactory<AppDbContext>` para los comandos.
- `AddSingleton(new AppReadDbContextFactory(connectionString))` para las consultas.
- `AddMediatR(...)` con `AddOpenBehavior(typeof(ValidationBehavior<,>))` y `AddValidatorsFromAssemblyContaining<AppDbContext>()`.

## Un comando, paso a paso

`POST /users`:

1. `UserEndpoints` arma `CreateUserCommand(name, email, password)` y llama a `mediator.Send`.
2. `ValidationBehavior` corre `CreateUserValidator`: nombre obligatorio y de hasta 100 caracteres, email con formato y hasta 256, contraseña de 8 a 100 si viene. Si falla, lanza `ValidationException` y el handler global responde `400`.
3. `CreateUserHandler` pide un contexto de escritura a la fábrica, normaliza el email (`Trim().ToLowerInvariant()`) y busca duplicados; si existe, lanza `ConflictException` (`409`).
4. Crea la entidad, hashea la contraseña si vino y hace `SaveChangesAsync`.
5. Devuelve `UserDto` y el endpoint responde `201` con `Location: /users/{id}`.

El contexto de escritura se crea por operación (`await using var db = await contextFactory.CreateDbContextAsync(...)`), nunca se comparte entre pedidos.

## Una consulta, paso a paso

`GET /users?isActive=true`:

1. `UserEndpoints` arma `GetUsersQuery(isActive)` y llama a `mediator.Send`.
2. `GetUsersHandler` pide el contexto a `AppReadDbContextFactory`, que abre la conexión en solo lectura y sin tracking.
3. Filtra por `isActive` si vino, ordena por `Id` y proyecta directo con `Select(user => new UserDto(...))`. La consulta la arma EF Core y la ejecuta SQLite; no se materializan entidades.
4. El endpoint responde `200` con la lista.

`GET /users/{id}`, `GET /users/{userId}/addresses` y `GET /currencies` siguen el mismo camino. `POST /currency/convert` también es consulta: no escribe nada y usa el contexto de lectura.

## Qué se gana y qué se pierde

**Se gana**

- El modelo de lectura no arrastra tracking ni el modelo de escritura: las consultas son proyecciones a DTO.
- El pipeline de validación es uno solo para todos los comandos.
- Cambiar la forma de leer no obliga a tocar los comandos, y al revés.

**Se pierde**

- Una indirección por pedido (endpoint → MediatR → handler), que para un CRUD chico se nota.
- Dos formas de acceder a la base en el mismo proyecto: hay que saber cuál usar.
- No hay consistencia eventual ni bases separadas: las dos fábricas apuntan al mismo archivo.

## La base

Una sola SQLite en archivo, en modo **WAL**. Las escrituras siguen de a una (SQLite bloquea el archivo, no la fila), pero las lecturas no esperan a que termine una escritura. En la carga masiva eso es lo que permite que el listado siga respondiendo mientras el lote se procesa.

## Los errores

Los handlers no arman respuestas HTTP: lanzan `ValidationException`, `NotFoundException` o `ConflictException`, y `GlobalExceptionHandler` las traduce a Problem Details (`400`, `404`, `409`). El `401` lo pone `ApiKeyFilter`; el `429`, el limitador de la carga masiva.

## Dónde está el código

- `src/Api/Program.cs`
- `src/Api/Endpoints/`
- `src/Api/Errors/GlobalExceptionHandler.cs`
- `src/Application/**/Commands/` y `src/Application/**/Queries/`
- `src/Application/Common/Behaviors/ValidationBehavior.cs`
- `src/Application/AppReadDbContextFactory.cs`
