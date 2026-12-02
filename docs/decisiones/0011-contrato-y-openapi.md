# 0011 — OpenAPI generado y Swagger

## Contexto

El enunciado describe la API; hacía falta una referencia escrita antes de codificar y, además, un documento que se pueda ver y probar desde el navegador.

## Alternativas

- **Generar el documento del código:** siempre coincide con los endpoints y deja de ser una decisión previa.
- **Escribir el contrato antes y compararlo con el generado:** obliga a pensar la API antes y detecta desvíos.
- **No tener contrato ni documento:** menos trabajo y menos verificable.

## Decisión

- El contrato se escribió antes del código, a partir del enunciado, y no se versiona en este repo. Sirvió como referencia para rutas, cuerpos y códigos.
- El documento que sirve la app es `openapi/v1.json` (`Microsoft.AspNetCore.OpenApi` 10.0.15), con Swagger UI (`Swashbuckle.AspNetCore.SwaggerUI` 10.0.1) en `/swagger`.
- Cada endpoint declara sus códigos con `.Produces<>()` y `.ProducesProblem()`, y lleva `.WithName()` y `.WithSummary()`. La API key se declara como esquema de seguridad para el botón *Authorize*.

## Porqué

- Escribir el contrato antes fuerza a decidir rutas, cuerpos y códigos sin la tentación de que el código «salga como salga».
- Swagger UI es la forma más rápida de probar a mano; el documento de .NET no trae la página.
- Declarar los códigos en el endpoint hace que el documento generado sea útil: muestra `201`, `400`, `401`, `404`, `409`, `413` y `429` donde corresponde, no todo `200`.

## Consecuencias

- El documento generado declara los códigos reales, los nombres y los resúmenes de cada operación. `/health` queda afuera porque no pasa por el grupo de endpoints.
- Mantener los `.Produces<>()` alineados con el handler es parte de tocar un endpoint: si cambia un código, hay que actualizar el metadata.
- El contrato previo vive fuera del repo público; el README ya no lo menciona.

## Dónde se ve

- `src/Api/Endpoints/`: los `.Produces<>()`, `.ProducesProblem()`, `.WithName()` y `.WithSummary()`.
- `src/Api/OpenApi/ApiKeySecurityTransformer.cs`: el esquema `X-API-KEY` en el documento.
- `src/Api/Program.cs`: `AddOpenApi`, `MapOpenApi` y `UseSwaggerUI`.
- `tests/Api.Tests/OpenApiTests.cs`: verifica los códigos de cada operación.
