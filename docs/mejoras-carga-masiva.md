# Mejoras para la carga masiva

Propuesta de evolución de `POST /users/bulk`, ordenada por impacto y esfuerzo. El estado actual, el recorrido y los topes están en [carga-masiva.md](carga-masiva.md); la decisión original, en [0005](decisiones/0005-carga-masiva-sincrona.md).

## Dónde estamos

Hoy el endpoint es síncrono, responde `200` con el resultado por ítem y tiene tres topes (5 MB, 1.000 ítems y una carga a la vez). El handler valida el lote, descarta duplicados y escribe con `Parallel.ForEachAsync`, un `DbContext` y un `SaveChanges` por ítem.

Eso alcanza para la prueba, y deja seis costos claros:

| Costo | Consecuencia |
|---|---|
| La request queda abierta hasta terminar | Timeouts de proxies y clientes; un lote grande bloquea al cliente |
| Un `SaveChanges` por ítem | Más round-trips de los necesarios contra el único escritor de SQLite |
| El hash de la contraseña corre dentro del pedido | CPU del proceso ocupada por el endpoint |
| No hay reintentos | Un `SQLITE_BUSY` o un corte de red pierde el ítem |
| No hay idempotencia | Un reintento del cliente duplica usuarios |
| No hay estado ni métricas | No se puede responder «¿cómo va?» ni «¿por qué falló?» |

## Criterios

Las propuestas se ordenan por cuatro criterios: **durabilidad** (no perder trabajo aceptado), **latencia percibida**, **throughput** y **costo de operación**. La regla es no agregar infraestructura que la POC no pueda levantar.

## 1. Carga asíncrona con estado

**Problema.** La respuesta tarda lo que tarda el lote. Con 1.000 usuarios y contraseñas, el cliente espera decenas de segundos.

**Propuesta.**

1. `POST /users/bulk` valida el sobre y encola: responde `202 Accepted` con `Location: /users/bulk/{jobId}` y `Retry-After`.
2. Una tabla `BulkJobs` guarda `id`, `idempotencyKey`, `status` (`Pending`, `Running`, `Completed`, `Failed`), `total`, `created`, `failed`, `createdAt`, `startedAt`, `finishedAt`.
3. Una tabla `BulkJobErrors` guarda el error por ítem (o un JSON con los errores).
4. Un `BackgroundService` con un `Channel<Guid>` acotado procesa los jobs con el handler actual.
5. `GET /users/bulk/{id}` devuelve el estado, los contadores y los errores paginados.

**Implementación en este repo.** El handler actual se parte en dos: `EnqueueBulkUsers` (valida el sobre y guarda el job) y `ProcessBulkJob` (el código de hoy). El `Channel` va en `Program.cs` como singleton; el worker, en `src/Api/Workers/`. El contrato de entrada no cambia.

**Lo que se gana.** El cliente no espera; el trabajo queda registrado; se puede reintentar y consultar. **Lo que cuesta.** Una tabla, un estado, un worker y consistencia eventual: el cliente tiene que hacer polling. Si el proceso muere, los `Running` quedan colgados: hay que recuperarlos al arrancar (pasarlos a `Pending`) o usar un broker.

**Referencias.** Richardson describe el request/response asíncrono como el estilo donde el cliente no espera respuesta inmediata (*Microservices Patterns*, p. 118). El `202` es exactamente «aceptado para procesar, todavía no terminó» (RFC 9110, §15.3.3). El patrón de *status monitor* de las guías de Microsoft es la forma estándar de exponer el progreso de una operación larga (Microsoft REST API Guidelines, LRO).

## 2. Idempotencia

**Problema.** Si el cliente reintenta porque no recibió la respuesta, el lote se procesa dos veces. El índice único del email evita duplicados, pero devuelve errores por ítem en vez de la misma respuesta.

**Propuesta.** Aceptar `Idempotency-Key`. Guardar `(key, hash del cuerpo, jobId)` con índice único; si llega la misma clave con el mismo cuerpo, devolver el job existente (`200` o `409` si el cuerpo cambió).

**Lo que se gana.** Reintentos seguros y una respuesta estable. **Lo que cuesta.** Una tabla, una política de expiración y decidir qué hacer si la clave se repite con otro cuerpo.

**Referencias.** El *Idempotent Receiver* de Hohpe y Woolf resuelve exactamente esto: el receptor puede recibir el mismo mensaje más de una vez y tiene que deduplicar (*Enterprise Integration Patterns*, p. 469). El encabezado `Idempotency-Key` está en un borrador del IETF y Stripe documenta la misma tabla con índice único. La guía de Microsoft recomienda receptores idempotentes antes que deduplicar a mano (*.NET Microservices Architecture*, p. 166).

## 3. Cola acotada y cuotas por cliente

**Problema.** El límite es global (una carga a la vez) y no distingue clientes. Tampoco hay rechazo temprano por cuota.

**Propuesta.**

- Cola acotada (capacidad 10, por ejemplo) con rechazo inmediato al llenarse: `429` + `Retry-After`.
- Cuota por API key (token bucket: N lotes por minuto).
- Límite de cuerpo por cliente, además del global de Kestrel.
- *Load shedding*: si la cola está llena, rechazar antes de deserializar.

**Lo que se gana.** Un cliente no puede consumir la capacidad de todos, y el rechazo es predecible. **Lo que cuesta.** Más configuración y un estado por cliente.

**Referencias.** Vitillo trata *load leveling* y *rate limiting* como las herramientas para absorber picos sin degradar (*Understanding Distributed Systems*, p. 154) y explica por qué rechazar temprano es más barato que encolar (*ibíd.*, p. 172). Google dedica un capítulo a *load shedding* y throttling (*Building Secure and Reliable Systems*, cap. 8). Para el rechazo, RFC 9110 define `Retry-After` (§10.2.3).

## 4. Escritura por lotes (chunks)

**Problema.** Un `SaveChanges` por ítem es el antipatrón que describe Smith: si hay muchos datos, conviene un `AddRange` y un solo `SaveChanges` (*EF Core in Action*, 2.ª ed., p. 492).

**Propuesta.** Partir el lote en chunks de 100 a 500, hacer `AddRange` y un `SaveChanges` por chunk dentro de una transacción. Si el chunk falla, se reintenta ítem por ítem para no perder el detalle por ítem. Mantener la validación y los duplicados como están.

**Lo que se gana.** Menos round-trips y menos transacciones; con SQLite, que tiene un solo escritor, es la mejora de throughput más directa. **Lo que cuesta.** Un error invalida el chunk entero y obliga al reproceso; hay que medir el tamaño óptimo.

**Referencias.** El *Unit of Work* de Fowler es el patrón que agrupa los cambios y los confirma como una unidad (*Patterns of Enterprise Application Architecture*, p. 184). Spring Batch aplica la misma idea con procesamiento *chunk-oriented*: leer, procesar y escribir por bloques, con transacción por chunk.

## 5. Deduplicación en la base

**Problema.** Hoy se consulta qué emails existen y después se inserta; entre la consulta y el `INSERT` puede colarse otro pedido.

**Propuesta.** Dejar el índice único como garantía y usar `INSERT ... ON CONFLICT DO NOTHING` (o `INSERT OR IGNORE` en SQLite) para los chunks; mapear las filas no insertadas a errores por ítem. Alternativa: mantener el chequeo actual y traducir el `DbUpdateException` como hoy.

**Lo que se gana.** Menos ventana de carrera y menos consultas. **Lo que cuesta.** Con `DO NOTHING` se pierde el motivo exacto; hay que cruzar el resultado con los emails enviados.

**Referencias.** La guía de SQLite documenta `ON CONFLICT` y el modo WAL; Allen y Owens explican el bloqueo por escritor (*The Definitive Guide to SQLite*, p. 175).

## 6. Reintentos y errores transitorios

**Problema.** Un `SQLITE_BUSY` o un corte momentáneo hace fallar el ítem, y el cliente no sabe si reintentar.

**Propuesta.** Clasificar errores: permanentes (validación, duplicado) no se reintentan; transitorios (`SQLITE_BUSY`, timeout, red) se reintentan con backoff exponencial y jitter, máximo 3 intentos. Los que agotan los intentos van a una tabla de fallos (o *dead letter*) con el motivo, consultable.

**Lo que se gana.** Menos falsos negativos y un lugar donde mirar. **Lo que cuesta.** Más código de infraestructura y riesgo de reintentar algo que no debía.

**Referencias.** Microsoft recomienda backoff exponencial con jitter para no sincronizar los reintentos (*.NET Microservices Architecture*, p. 321). Vitillo explica que reintentar sin backoff empeora la saturación (*Understanding Distributed Systems*, p. 165). El *Dead Letter Channel* de Hohpe y Woolf es el destino de los mensajes que no se pueden procesar (*Enterprise Integration Patterns*, p. 123).

## 7. Hash de contraseñas fuera del request

**Problema.** PBKDF2 con 210.000 iteraciones cuesta CPU por usuario; con 1.000 usuarios es el costo dominante del lote y ocurre dentro de la request.

**Propuesta.** Mover el hash al worker (con la mejora 1) y limitar su concurrencia. Si se puede sumar una dependencia, pasar a **Argon2id** (19 MiB, 2 iteraciones, 1 hilo), que es lo que OWASP recomienda hoy. Otra opción es aceptar un `passwordHash` ya calculado por un cliente confiable; para esta API no.

**Lo que se gana.** La request deja de cargar con el costo y el algoritmo mejora. **Lo que cuesta.** Una dependencia nueva y más memoria por hash (Argon2id usa 19 MiB por operación: hay que acotar la concurrencia).

**Referencias.** OWASP recomienda Argon2id con 19 MiB, `t=2`, `p=1` (*Password Storage Cheat Sheet*); si no está, scrypt o PBKDF2 con 210.000 iteraciones para SHA-512.

## 8. Observabilidad

**Problema.** No hay forma de saber cuántos lotes se procesaron, cuánto tardaron ni por qué falló un ítem, salvo leer los logs.

**Propuesta.** Métricas (`bulk_jobs_total`, `bulk_items_processed_total`, `bulk_items_failed_total{reason}`, duración), logs estructurados con `jobId` y `correlationId`, y spans de OpenTelemetry para el productor y el consumidor del job. Con la mejora 1, el `GET` de estado ya es una fuente de verdad.

**Lo que se gana.** Diagnóstico y capacidad de alertar. **Lo que cuesta.** Instrumentación y un backend de métricas (en la POC, alcanza con el log y `/health`).

**Referencias.** OpenTelemetry distingue el span del productor del job del consumidor que lo procesa después. El *Correlation Identifier* de Hohpe y Woolf es el campo que permite seguir un pedido a través de los pasos (*Enterprise Integration Patterns*, p. 155).

## 9. Contrato y evolución

**Propuesta.**

- Documentar los códigos en el OpenAPI generado con `.Produces<>()`; ya está hecho y lo verifica `tests/Api.Tests/OpenApiTests.cs` (ver [0011](decisiones/0011-contrato-y-openapi.md)).
- Errores con `code` estable además del mensaje, para que el cliente decida sin parsear texto.
- En la versión asíncrona: `Location`, `Retry-After` y un `status` legible.
- Paginar los errores de un lote grande.

**Referencias.** Las guías de Microsoft describen el `status monitor` con estado, parámetros y resultado (Microsoft REST API Guidelines, LRO). Problem Details ya está implementado (RFC 9457).

## 10. Pruebas

**Propuesta.** Pruebas de carga con k6 o NBomber (lotes de 100, 500 y 1.000), prueba de idempotencia (misma clave dos veces), prueba de concurrencia (dos lotes a la vez) y prueba de caos (matar el worker a mitad y verificar que el job se recupera).

**Lo que se gana.** Números para elegir los topes y confianza en las mejoras. **Lo que cuesta.** Tiempo de armado y un entorno que aguante la carga.

## Prioridad sugerida

| Mejora | Impacto | Esfuerzo | Cuándo |
|---|---|---|---|
| Métricas y logs con `jobId` | Alto | Bajo | Ya |
| Chunks con un `SaveChanges` | Medio | Bajo | Ya, después de medir |
| Reintentos con backoff | Medio | Medio | Antes de exponer a clientes |
| Idempotencia | Alto | Medio | Antes de exponer a clientes |
| Asíncrona con estado | Alto | Alto | Si el volumen crece |
| Cuotas por cliente | Medio | Bajo | Si hay más de un cliente |
| Hash fuera del request | Alto con contraseñas | Medio | Con la asíncrona |
| Pruebas de carga | Alto | Medio | Antes de tocar los topes |

## Lo que no haría

- **Broker externo** (RabbitMQ, SQS) sin un segundo proceso que lo consuma: agrega operación y no cambia nada en una sola instancia.
- **Outbox transaccional**: es para publicar eventos junto con la escritura, y acá no hay eventos que publicar.
- **Streaming NDJSON** para el lote: el contrato del enunciado manda un JSON único.
- **SQL crudo para el `INSERT` masivo**: primero medir; los chunks con EF Core probablemente alcancen.

## Referencias

**Libros**

- Hohpe, G. y Woolf, B. *Enterprise Integration Patterns*. Addison-Wesley, 2003: *Idempotent Receiver* p. 469, *Competing Consumers* p. 447, *Dead Letter Channel* p. 123, *Correlation Identifier* p. 155.
- Richardson, C. *Microservices Patterns*. Manning, 2018: request/response asíncrono, p. 118.
- Bellemare, A. *Building Event-Driven Microservices*. O'Reilly, 2025: tablas de *transactional outbox*, p. 169.
- Vitillo, R. *Understanding Distributed Systems*: *load leveling* y *rate limiting*, p. 154; reintentos con backoff, p. 165.
- Fowler, M. *Patterns of Enterprise Application Architecture*. Addison-Wesley, 2002: *Unit of Work*, p. 184.
- Smith, J. P. *Entity Framework Core in Action*, 2.ª ed. Manning, 2021: antipatrón de llamar `SaveChanges` muchas veces, p. 492.
- Allen, G. y Owens, M. *The Definitive Guide to SQLite*: bloqueo de escritor, p. 175.
- Microsoft. *.NET Microservices Architecture for Containerized .NET Applications*, v7.0: receptores idempotentes, p. 166; backoff con jitter, p. 321.
- Google. *Building Secure and Reliable Systems*: *load shedding* y throttling, cap. 8.

**Documentación**

- RFC 9110, §15.3.3 (`202 Accepted`) y §10.2.3 (`Retry-After`): <https://www.rfc-editor.org/rfc/rfc9110>
- *The Idempotency-Key HTTP Header Field* (IETF, borrador): <https://datatracker.ietf.org/doc/draft-ietf-httpapi-idempotency-key-header/>
- Stripe, *Idempotent requests*: <https://docs.stripe.com/api/idempotent_requests>
- Microsoft REST API Guidelines, *Long-Running Operations*: <https://github.com/microsoft/api-guidelines>
- OWASP, *Password Storage Cheat Sheet*: <https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html>
- Spring Batch, *Chunk-oriented processing*: <https://docs.spring.io/spring-batch/reference/step/chunk-oriented-processing.html>
- SQLite, *Write-Ahead Logging*: <https://www.sqlite.org/wal.html>
- OpenTelemetry, *Concepts* (spans de productor y consumidor): <https://opentelemetry.io/docs/concepts/>
