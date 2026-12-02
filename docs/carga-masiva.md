# Carga masiva de usuarios

Cómo funciona `POST /users/bulk`, qué hace con cada ítem y dónde están los límites. La decisión y sus topes están en [0005](decisiones/0005-carga-masiva-sincrona.md).

## La entrada y la salida

El cuerpo es el del enunciado:

```json
{
  "users": [
    { "name": "Ana", "email": "ana@test.com", "password": "Password123!" },
    { "name": "Luis", "email": "luis@test.com" }
  ]
}
```

La respuesta es `200` con el resultado por ítem:

```json
{
  "total": 2,
  "created": 1,
  "failed": 1,
  "errors": [
    { "index": 1, "email": "luis@test.com", "reason": "El email no tiene un formato válido." }
  ]
}
```

`index` es la posición **base 0** dentro de `users`. `created + failed = total`.

## El recorrido, paso a paso

1. **Binding.** El endpoint recibe `BulkCreateUsersRequest` y arma `BulkCreateUsersCommand` con la lista de `BulkUserItem(name, email, password)`.
2. **El sobre.** `ValidationBehavior` corre `BulkCreateUsersValidator`: la lista no puede estar vacía (`400`) ni pasar `Bulk:MaxItems` (`400`).
3. **Validación por ítem.** El handler valida cada usuario con el mismo `CreateUserValidator` del alta: nombre, email y contraseña. Los inválidos van a `errors` y no llegan a la base.
4. **Normalización.** El email se guarda como `Trim().ToLowerInvariant()`.
5. **Duplicados dentro del lote.** Un `HashSet` recuerda los emails ya vistos; el segundo repetido falla con «Email repetido dentro del lote.».
6. **Duplicados en la base.** Una sola consulta trae los emails que ya existen; los que están fallan con «Ya existe un usuario con el email …». El índice único del email queda como última garantía ante una carrera.
7. **Escritura en paralelo.** Los que quedaron se procesan con `Parallel.ForEachAsync`, `MaxDegreeOfParallelism = Environment.ProcessorCount`. Cada ítem pide **su propio** `DbContext` a `IDbContextFactory`, crea la entidad, hashea la contraseña si vino y hace un `SaveChangesAsync`. Si el `DbUpdateException` es una violación del índice único (código 19 de SQLite) se informa como email duplicado; cualquier otro error de base o excepción se registra con `ILogger` y se informa con el tipo de error.
8. **Resultado.** Se juntan los fallos por posición, se cuentan los creados y se ordenan los errores por `index`.

Las escrituras quedan en fila: SQLite admite un solo escritor. El paralelismo está en el hash y el guardado, que es donde se va el tiempo; la validación es secuencial porque es barata.

## Los topes

| Tope | Valor | Respuesta | Dónde se aplica |
|---|---|---|---|
| Cuerpo | 5 MB | `413` | Kestrel, antes del pipeline (Problem Details propio) |
| Ítems | 1.000 | `400` | `BulkCreateUsersValidator` |
| Cargas simultáneas | 1 | `429` | Rate limiter `bulk`, con `QueueLimit = 0` |

Los tres salen de la sección `Bulk` de `appsettings.json` (`MaxBodyBytes`, `MaxItems`, `MaxConcurrentRequests`) y se pueden cambiar sin recompilar.

## Por qué estos topes

Ninguno sale del enunciado: son cotas elegidas para esta POC. El criterio fue que un pedido no se coma la memoria del proceso ni bloquee la única escritura de SQLite.

- **5 MB de cuerpo.** El JSON se lee y se deserializa completo en memoria antes de que el handler vea nada. Kestrel permite 30 MB por pedido por omisión; 5 MB deja lugar de sobra (el JSON de ejemplo pesa 386 bytes) y acota lo que puede crecer el proceso con un solo pedido. Además, cuanto más grande el cuerpo, más tarda la deserialización, y todo eso pasa antes de poder rechazar el lote por otra razón.
- **1.000 ítems.** Cada ítem cuesta una validación, un `DbContext`, un `SaveChanges` y, si trae contraseña, un hash PBKDF2 de 210.000 iteraciones, que es CPU pura. Mil usuarios en un pedido ya es un lote grande para una respuesta síncrona; por encima de eso conviene el camino asíncrono. También acota el tamaño de la lista de errores de la respuesta.
- **Una carga a la vez.** Mientras procesa, el endpoint tiene la request abierta y un contexto por ítem. Dos cargas simultáneas duplican la memoria y compiten por el único escritor de SQLite: la segunda igual tendría que esperar, y mientras tanto frena las lecturas y los demás endpoints. Con `QueueLimit = 0` se rechaza en el acto con `429`, que es más predecible que encolarla sin saber cuánto va a tardar.

Los tres se ajustan en la configuración. Si se suben, conviene medir antes el tiempo de respuesta y la memoria del proceso.

## La contraseña

Es opcional, igual que en el alta. Si viene, se valida (8 a 100) y se hashea con `PasswordHasher<User>` a 210.000 iteraciones. El hash nunca se devuelve.

## Ejemplo

```bash
curl -X POST http://localhost:5000/users/bulk \
  -H 'X-API-KEY: dev-only-change-me' -H 'Content-Type: application/json' \
  --data @sample-data/bulk_users_test.json
```

El archivo `sample-data/bulk_users_test.json` trae los cuatro usuarios del enunciado, con `password` para mostrar que se guarda hasheada.

## Límites conocidos

- Es **síncrona**: la respuesta llega cuando termina el lote. Un lote grande ocupa la request hasta el final.
- El siguiente paso natural es `202` con un id, una tabla de pedidos y un worker, y consultar con `GET /users/bulk/{id}`.
- El `413` y el `429` se probaron a mano: `TestServer` no aplica el límite de Kestrel ni reproduce la concurrencia real.

Las propuestas para resolver estos límites —asíncrona con estado, idempotencia, chunks, reintentos y métricas— están en [mejoras-carga-masiva.md](mejoras-carga-masiva.md).

## Dónde está el código

- `src/Api/Endpoints/UserEndpoints.cs`: el endpoint y `RequireRateLimiting("bulk")`.
- `src/Application/Users/Commands/BulkCreateUsers/BulkCreateUsers.cs`: handler y validadores.
- `src/Application/Users/BulkOptions.cs`: los topes.
- `src/Api/Program.cs`: límite de Kestrel y limitador.
- `tests/Api.Tests/BulkTests.cs`: tres tests de integración.
