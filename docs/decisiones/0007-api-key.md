# 0007 — API key y configuración

## Contexto

El enunciado pide autenticación con `X-API-KEY`, una clave de prueba en `appsettings.json` y la real por variable de entorno. `/health` tiene que responder sin clave, porque lo usa el contenedor.

## Alternativas

- **JWT u OAuth:** más completo y fuera de alcance; agrega emisor, validación y un usuario.
- **Un middleware global:** cubre todo y obliga a exceptuar `/health` y Swagger a mano.
- **Un filtro sobre el grupo de endpoints:** la clave protege la API y deja afuera lo que se mapea antes.

## Decisión

- Filtro de endpoint (`ApiKeyFilter`) sobre el grupo que contiene usuarios, direcciones y divisas.
- Comparación con `CryptographicOperations.FixedTimeEquals`.
- `401` con Problem Details si falta o no coincide.
- En Development corre la clave de prueba `dev-only-change-me`; fuera de Development la app **no arranca** si la clave falta o sigue siendo la de prueba. La real entra por `ApiKey__Value`.

## Porqué

- El filtro deja `/health` fuera sin condiciones especiales: se mapea antes del grupo.
- La comparación en tiempo constante evita filtrar la clave por diferencias de tiempo.
- Fallar al arrancar es más seguro que arrancar en producción con la clave de prueba.
- La clave por variable de entorno es lo que pide el factor 5: el código se puede publicar sin exponer nada.

## Consecuencias

- Una sola clave para toda la API: sirve para una POC, no para permisos por usuario.
- La clave de prueba está en el repo a propósito y no sirve fuera de Development.
- El compose la toma de un `.env` que no va a git; el ejemplo está en `.env.example`.

## Dónde se ve

- `src/Api/Filters/ApiKeyFilter.cs`.
- `src/Api/Program.cs`: el chequeo de arranque y el `MapGroup` con el filtro.
- `src/Api/appsettings.json`: la clave de prueba.
- `compose.yaml` y `.env.example`.
