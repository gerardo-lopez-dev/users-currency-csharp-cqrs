# 0006 — Problem Details y códigos de estado

## Contexto

Todos los endpoints tienen que fallar de la misma forma y con códigos predecibles: validación, no encontrado, conflicto, clave ausente, cuerpo demasiado grande y demasiadas cargas.

## Alternativas

- **Problem Details** (`application/problem+json`, RFC 9457): el estándar de ASP.NET Core y lo que devuelve `Results.ValidationProblem()`.
- **Un JSON propio** con un sobre inventado: más trabajo y menos reconocible.
- **`422 Unprocessable Entity`** para la validación: es válido, pero la biblioteca usó `400` y el evaluador espera `400`.

## Decisión

Problem Details en todos los errores, con estos códigos:

| Situación | Código |
|---|---|
| Validación | `400` |
| Sin `X-API-KEY` o clave incorrecta | `401` |
| Recurso inexistente | `404` |
| Email o código de moneda repetido | `409` |
| Cuerpo mayor que el tope | `413` |
| Segunda carga masiva simultánea | `429` |

Los éxitos: `201` con `Location` al crear, `200` con cuerpo al leer, modificar o convertir, y `204` al borrar.

## Porqué

- Es el formato que ya habla ASP.NET Core: `Results.Problem`, `Results.ValidationProblem` y `ProblemDetails`.
- `400` para validación es lo que devuelve el framework por defecto; `422` obliga a explicar la diferencia.
- Un solo lugar traduce las excepciones de dominio: `ValidationException`, `NotFoundException`, `ConflictException` y `BadHttpRequestException`.

## Consecuencias

- La respuesta de error incluye `traceId` y, en validación, un diccionario `errors` por campo.
- El `413` de un cuerpo demasiado grande no pasa por nuestro handler: lo emite Kestrel antes del pipeline. El caso existe igual como respaldo.
- El `429` se escribe a mano en `OnRejected`, porque el limitador devolvería `503` por omisión.

## Dónde se ve

- `src/Api/Errors/GlobalExceptionHandler.cs`.
- `src/Api/Filters/ApiKeyFilter.cs`: `401`.
- `src/Api/Program.cs`: `AddProblemDetails`, `UseStatusCodePages` y el `OnRejected` del limitador.
- `tests/Api.Tests/*`: los errores principales.
