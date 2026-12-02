# 0012 — Asistencia de IA

## Contexto

Este proyecto se desarrolló con asistencia de IA. Conviene decirlo y, sobre todo, dejar claro qué decidió la persona y qué hizo la IA: si no, el lector no sabe a quién atribuir el criterio.

## Cómo se trabajó

El trabajo se dividió en historias del [backlog](../backlog.md). Cada una siguió el mismo flujo:

1. La persona definía qué hacía falta y la IA proponía un plan en `docs/plans/`.
2. La persona leía el plan y lo aprobaba o lo corregía.
3. La IA escribía código, tests y documentos; la persona los revisaba, los probaba y aprobaba los commits.
4. La persona hacía el *rebase and merge* del PR.

## Qué decidió la persona

Las decisiones de diseño, todas registradas en esta carpeta:

- Qué librerías y versiones (MediatR 12.5.0 por la licencia, FluentValidation 12.2.0, xUnit v3).
- La forma de la carga masiva y sus topes: 5 MB, 1.000 ítems y una carga a la vez.
- El redondeo de la conversión y las tasas de ejemplo.
- Que la contraseña sea opcional y cómo se hashea.
- Que el borrado sea en cascada y no lógico.
- El alcance del contenedor, el health y el CI.
- Que el repo sea público.

## Qué hizo la IA

Proponer alternativas y escribir el primer borrador de código, tests, planes y documentos. También señaló desvíos y verificó el estado del repo, pero cada afirmación se contrastó con el código y cada entrega pasó por la revisión de la persona.

## Porqué se dice

- La autoría del criterio es de la persona; la herramienta no decide.
- Un evaluador que lea los commits no encuentra atribución de agentes, y eso es deliberado: la regla está en `AGENTS.md`.
- El registro de decisiones queda como rastro verificable de lo que se eligió y por qué.

## Dónde se ve

- `AGENTS.md`: la regla de no atribuir a agentes en commits ni PR.
- `docs/plans/`: un plan por historia, con su estado y sus desvíos.
- `docs/decisiones/`: esta carpeta.
- `docs/backlog.md`: las historias y sus PR.
