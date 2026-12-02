# 0011 — Contrato primero y el OpenAPI generado

## Contexto

El enunciado describe la API; el proyecto necesitaba una referencia escrita antes de codificar y, además, un documento que se pueda ver desde el navegador.

## Alternativas

- **Generar el contrato del código:** siempre coincide y deja de ser una decisión previa.
- **Escribir el contrato antes y compararlo con el generado:** obliga a pensar la API antes y detecta desvíos.
- **No tener contrato:** menos trabajo y menos verificable.

## Decisión

- El contrato (`contract/openapi.yaml`) se escribió antes del código, a partir del enunciado, y no se versiona en este repo.
- El documento que sirve la app es `openapi/v1.json` (`Microsoft.AspNetCore.OpenApi` 10.0.15), con Swagger UI (`Swashbuckle.AspNetCore.SwaggerUI` 10.0.1) en `/swagger`.

## Porqué

- Escribir el contrato antes fuerza a decidir rutas, cuerpos y códigos sin la tentación de que el código «salga como salga».
- Swagger UI es la forma más rápida de probar a mano; el documento de .NET no trae la página.
- La comparación del 2026-12-02 mostró que coinciden rutas, métodos y esquemas de entrada.

## Consecuencias

- El documento generado **no declara los códigos de estado** (todo figura como `200`) y **no incluye `/health`**. Para las respuestas manda el contrato.
- Si se quisiera que el generado sea fiel, hay que agregar `.Produces<>()` a cada endpoint; no se hizo para no tocar código a último momento.
- El contrato vive fuera del repo público; el README lo aclara.

## Dónde se ve

- `src/Api/Program.cs`: `AddOpenApi`, `MapOpenApi` y `UseSwaggerUI`.
- `README.md`: sección «Decisiones», entrada del contrato.
- `docs/plans/0007-readme-de-entrega.md`: el contrato como paso previo.
