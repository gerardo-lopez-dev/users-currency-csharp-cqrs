# Defensa oral

Respuestas cortas para las preguntas previsibles. El detalle está en los ADR enlazados.

## ¿Por qué `Parallel.ForEachAsync` si SQLite serializa las escrituras?

Porque lo pide el enunciado y porque el trabajo pesado no es el `INSERT`: el hash de la contraseña son 210.000 iteraciones de PBKDF2, CPU pura, y ahí sí se gana. Cada ítem usa su propio `DbContext` de la fábrica y el `SaveChanges` se serializa solo. En PostgreSQL, con bloqueo por fila, el mismo código escalaría las escrituras. Está en [0005](decisiones/0005-carga-masiva-sincrona.md) y [docs/carga-masiva.md](carga-masiva.md).

## ¿Por qué la contraseña es opcional?

Porque el enunciado la pide en la tabla pero sus dos ejemplos —el `POST /users` y el JSON masivo— no la traen: si fuera obligatoria, los ejemplos del propio enunciado darían `400`. Si viene, se valida, se hashea con `PasswordHasher<User>` a 210.000 iteraciones y nunca se devuelve. Está en [0002](decisiones/0002-contrasena-opcional.md).

## ¿Qué hizo la IA y qué hice yo?

La IA escribió el primer borrador de código, tests y documentos; yo definí el alcance, aprobé cada plan y tomé las decisiones de diseño. Tres decisiones concretas:

1. **MediatR 12.5.0** en vez de la 13, porque es la última con Apache-2.0 y la 13 exige licencia dual y `LicenseKey` ([0001](decisiones/0001-mediatr.md)).
2. **Contraseña opcional** leyendo los ejemplos del enunciado, no la tabla ([0002](decisiones/0002-contrasena-opcional.md)).
3. **Carga masiva síncrona con resultado por ítem**, y descartar `202` + worker, `207` y streaming para esta escala ([0005](decisiones/0005-carga-masiva-sincrona.md), [alternativas](alternativas.md)).

El detalle de la división de trabajo está en [0012](decisiones/0012-asistencia-de-ia.md).

## Si preguntan por los códigos de error

- `400` validación, `401` sin API key, `404` no existe, `409` email o código de moneda repetido, `413` cuerpo mayor a 5 MB, `429` otra carga masiva en curso.
- Los `409` salen de `ConflictException` y, si dos pedidos pasan la validación a la vez, del índice único de SQLite (`SqliteErrorCode == 19`) traducido en `GlobalExceptionHandler`.
- Todo error es Problem Details (`application/problem+json`) con `traceId`.
