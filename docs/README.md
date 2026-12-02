# Documentación del repo

Qué hay en `docs/` y cuándo leer cada cosa.

| Documento | Para qué |
|---|---|
| [README](../README.md) | Qué es la API, cómo correrla, los endpoints y qué quedó hecho. |
| [Backlog](backlog.md) | Las historias hechas, con su PR y su plan. |
| [Planes](plans/) | Un plan por historia: qué se hizo, cómo se probó y qué se desvió. |
| [Decisiones](decisiones/) | Un registro por decisión de diseño: contexto, alternativas, porqué y consecuencias. |
| [CQRS](cqrs.md) | Cómo viaja un comando y una consulta, y por qué hay dos contextos. |
| [Carga masiva](carga-masiva.md) | Cómo funciona `POST /users/bulk`, sus topes y sus límites. |
| [Mejoras para la carga masiva](mejoras-carga-masiva.md) | Propuesta de evolución del bulk, ordenada por impacto y esfuerzo, con referencias. |
| [Alternativas](alternativas.md) | Lo que se evaluó y no se hizo, con el motivo. |
| [Referencias](referencias.md) | La bibliografía citada en las decisiones. |
| [Prueba manual](prueba-manual.md) | La prueba paso a paso con `curl`, incluida la carga masiva y los topes. |
| [Defensa oral](defensa-oral.md) | Respuestas cortas para las preguntas de la evaluación. |

## Orden sugerido

1. El README, para levantar la API.
2. [CQRS](cqrs.md) y [carga masiva](carga-masiva.md), que son las dos piezas que el enunciado evalúa.
3. [Decisiones](decisiones/), cuando aparezca la pregunta «¿por qué así?».

El enunciado completo no se versiona: el PDF queda en local y en el README está el resumen.
