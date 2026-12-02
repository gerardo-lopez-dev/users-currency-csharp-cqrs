# 0005 — Carga masiva síncrona y sus topes

## Contexto

El enunciado pide `POST /users/bulk` con el cuerpo `{ "users": [ ... ] }` y una respuesta que diga cuántos se crearon y cuáles fallaron, con el motivo. Hay que decidir si el pedido se responde cuando termina o se acepta y se procesa después.

## Alternativas

- **Asíncrona:** `202` con un id, una tabla de pedidos, un worker y `GET /users/bulk/{id}`. Aguanta lotes enormes y agrega tabla, worker, estados y una consulta más.
- **Síncrona con resultado por ítem:** `200` con `{ total, created, failed, errors: [...] }`. Simple y es lo que el enunciado describe.
- **`207 Multi-Status`:** pensado para WebDAV; poca gente lo espera.

## Decisión

Síncrona, `200` con el resultado por ítem. Topes configurables en la sección `Bulk` de `appsettings.json`: **5 MB** de cuerpo (`413`), **1.000 ítems** (`400`) y **una carga a la vez** (`429`).

## Porqué

- El enunciado pide el resultado en la respuesta; el worker no aporta nada a esta escala.
- Los topes protegen la memoria del proceso y la única escritura de SQLite: un lote de 1.000 usuarios se procesa y se responde en el mismo pedido.
- El límite de concurrencia con `QueueLimit = 0` rechaza la segunda carga en el acto, en vez de encolarla y multiplicar la memoria.
- El `413` lo corta Kestrel antes del pipeline, con su propio Problem Details; el `400` de ítems y el `429` los pone la aplicación.

## Consecuencias

- Un lote grande bloquea la request hasta terminar. El siguiente paso natural es `202` + worker; el detalle está en [mejoras-carga-masiva.md](../mejoras-carga-masiva.md).
- Los tres topes se ajustan sin recompilar, cambiando la configuración.
- El `413` y el `429` se cubren con prueba manual: `TestServer` no aplica el límite de Kestrel ni reproduce la concurrencia real.

## Dónde se ve

- `src/Api/Endpoints/UserEndpoints.cs`: `RequireRateLimiting("bulk")`.
- `src/Api/Program.cs`: límite de Kestrel y limitador con `OnRejected`.
- `src/Application/Users/BulkOptions.cs` y `src/Api/appsettings.json`: los tres topes.
- `src/Application/Users/Commands/BulkCreateUsers/BulkCreateUsers.cs`: el handler.
- El recorrido completo y el porqué de cada tope, en [docs/carga-masiva.md](../carga-masiva.md).
