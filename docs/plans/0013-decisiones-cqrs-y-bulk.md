# Plan — 0013: Decisiones, CQRS y carga masiva documentados

- **Tipo:** `Técnica`.
- **Historia:** como evaluador quiero entender por qué se decidió cada cosa, cómo funcionan el CQRS y la carga masiva, y qué parte hizo la IA, sin leer el código.
- **Rama:** `docs/0013-add-decision-docs`, desde `main` (`a39cdf7`).
- **Estado:** Hecho; PR [#15](https://github.com/gerardo-lopez-dev/users-currency-csharp-cqrs/pull/15).

## Contexto

El README explica el qué; el porqué está repartido entre la ficha, el resumen y los planes, material que no se publica con el repo. Las dos piezas que más pesan en la evaluación —CQRS y carga masiva— no tienen un documento propio, y el README no aclara que se trabajó con asistencia de IA y que las decisiones las tomó la persona.

## Qué se hace

1. **`docs/decisiones/`** con un índice y un registro por decisión. Formato fijo: contexto, alternativas, decisión, porqué, consecuencias y dónde se ve en el código.

   | NNNN | Decisión |
   |---|---|
   | 0001 | MediatR 12.5.0 y la licencia |
   | 0002 | Contraseña opcional y hasheada |
   | 0003 | Tasas de ejemplo y redondeo |
   | 0004 | Una base y dos contextos |
   | 0005 | Carga masiva síncrona y sus topes |
   | 0006 | Problem Details y códigos de estado |
   | 0007 | API key y configuración |
   | 0008 | Borrado en cascada |
   | 0009 | Tests de integración |
   | 0010 | Contenedor, health y CI |
   | 0011 | Contrato primero y los límites del OpenAPI generado |
   | 0012 | Asistencia de IA: cómo se usó y qué se decidió acá |

2. **`docs/cqrs.md`**: el recorrido de un comando y de una consulta con los tipos reales, las dos fábricas, la base única con WAL, y qué se gana y qué se pierde.
3. **`docs/carga-masiva.md`**: el endpoint paso a paso con los números reales, los tres topes, duplicados, contraseña, resultado por ítem, un `curl` de ejemplo y los límites conocidos.
4. **`docs/README.md`**: índice de la carpeta: backlog, planes, decisiones, CQRS y carga masiva.
5. **`README.md`**: sección «Documentación» que enlaza todo lo anterior, y un párrafo en la introducción sobre la asistencia de IA, con enlace al registro 0012.

## Preguntas abiertas

- **Cómo se nombra la IA.** Propongo «asistencia de IA», en genérico, sin nombrar modelos ni sesiones: la persona queda como autora de las decisiones y de la entrega. `AGENTS.md` ya lo permite (la mención de la IA va en el README). Si querés nombrar las herramientas, decime cuáles.

## Cómo se prueba

- `dotnet build` y `dotnet test`: no se toca código, así que tienen que seguir en 0 warnings y 10/10.
- Revisar que cada enlace relativo del README y de `docs/README.md` resuelva.
- Contrastar cada afirmación con el código: `Program.cs`, los handlers, las fábricas, `BulkOptions` y `appsettings.json`.

## Archivos

Nuevos: `docs/README.md`, `docs/cqrs.md`, `docs/carga-masiva.md`, `docs/decisiones/README.md` y doce registros en `docs/decisiones/`.

Modificados: `README.md` y `docs/backlog.md` (altas de la historia).
