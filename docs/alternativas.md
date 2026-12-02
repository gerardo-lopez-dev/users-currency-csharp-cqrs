# Alternativas evaluadas

Lo que se consideró y no se hizo, con el motivo. Las decisiones tomadas están en [decisiones/](decisiones/).

| Alternativa | Qué aporta | Por qué no está |
|---|---|---|
| **Carga masiva asíncrona:** `202` con un id, tabla de pedidos e ítems, un `BackgroundService` con `Channel` y `GET /users/bulk/{id}` | No bloquea la request y aguanta lotes grandes y picos | El enunciado pide el resultado en la respuesta; a esta escala el worker agrega tabla, estados y una consulta más. Es el siguiente paso si los lotes crecen |
| **`207 Multi-Status`** | Resultado por ítem con semántica HTTP | Viene de WebDAV y poca gente lo espera; el `200` con resumen se lee mejor |
| **Streaming (NDJSON o procesar a medida que llega)** | Menos memoria con lotes enormes | El cliente y el contrato se complican, y el enunciado manda un JSON único |
| **Un solo `SaveChanges` para todo el lote** | Atomicidad: entra todo o no entra nada | Se perdería el resultado por ítem que pide el enunciado, y un solo error obligaría a reintentar todo |
| **Cola externa (RabbitMQ, SQS)** | Desacople y reintentos entre procesos | Infraestructura que la POC no tiene; el worker en proceso alcanza |
| **Clave de idempotencia** (`Idempotency-Key`) | Reintentos seguros sin duplicar usuarios | No lo pide el enunciado; el índice único del email ya evita duplicados |
| **CQRS con base de lectura propia** | Escalar lecturas sin tocar la escritura | Consistencia eventual y sincronización; con una sola base no hay nada que sincronizar (ver [0004](decisiones/0004-una-base-dos-contextos.md)) |
| **Motor con bloqueo por fila** (PostgreSQL, SQL Server) | Escrituras concurrentes de verdad | El enunciado fija SQLite; migrar cambia el stack y el despliegue |
| **Contexto de EF Core en Infrastructure** | Capas más puras | Obliga a interfaces y cableado extra; se documentó la excepción en la [0013](decisiones/0013-dbcontext-en-application.md) |
