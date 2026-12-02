# Decisiones

Un registro por cada decisión de diseño que no era obvia. Explican el porqué, no el qué: el qué está en el código y en el [README](../README.md).

## Cómo se leen

Cada registro tiene la misma forma:

- **Contexto:** qué obligaba el enunciado o el problema.
- **Alternativas:** qué se evaluó, con lo que se gana y lo que se pierde.
- **Decisión:** qué se eligió.
- **Porqué:** el motivo, atado al enunciado o a una fuente.
- **Consecuencias:** qué se acepta a cambio y qué queda abierto.
- **Dónde se ve:** los archivos del repo que la implementan.

Las decisiones se toman antes de codificar y no se reabren sin motivo. Si una cambia, se actualiza su registro y el README.

## Índice

| NNNN | Decisión |
|---|---|
| [0001](0001-mediatr.md) | MediatR 12.5.0 y la licencia |
| [0002](0002-contrasena-opcional.md) | Contraseña opcional y hasheada |
| [0003](0003-tasas-y-redondeo.md) | Tasas de ejemplo y redondeo |
| [0004](0004-una-base-dos-contextos.md) | Una base SQLite y dos contextos |
| [0005](0005-carga-masiva-sincrona.md) | Carga masiva síncrona y sus topes |
| [0006](0006-problem-details.md) | Problem Details y códigos de estado |
| [0007](0007-api-key.md) | API key y configuración |
| [0008](0008-borrado-en-cascada.md) | Borrado en cascada |
| [0009](0009-tests-de-integracion.md) | Tests de integración |
| [0010](0010-contenedor-health-ci.md) | Contenedor, health y CI |
| [0011](0011-contrato-y-openapi.md) | Contrato primero y el OpenAPI generado |
| [0012](0012-asistencia-de-ia.md) | Asistencia de IA |
| [0013](0013-dbcontext-en-application.md) | El `DbContext` en Application |

## Lo que no está acá

- **Cómo funciona el CQRS:** [docs/cqrs.md](../cqrs.md).
- **Cómo funciona la carga masiva:** [docs/carga-masiva.md](../carga-masiva.md).
- **Qué se hizo y en qué orden:** [docs/backlog.md](../backlog.md) y los [planes](../plans/).
