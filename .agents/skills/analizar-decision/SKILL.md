---
name: analizar-decision
description: "Analizar una decisión de la prueba de banco (versiones, topes, redondeo, alternativas) con opciones, trade-offs y fuentes, y anotarla en la ficha o el resumen. Triggers: decidir, versión, tope, redondeo, alternativa, trade-off, por qué, comparar opciones."
---

# Analizar una decisión en la prueba

El método completo vive en el padre. Leelo y seguilo desde su ubicación; sus enlaces relativos (`../../../docs/...`) resuelven contra el archivo, no contra este repo:

`/mnt/things/projects/backend-foundations/.claude/skills/analizar-decision/SKILL.md`

Para escribir en el padre, usá las rutas absolutas de abajo.

## Versión liviana para esta POC

Con el plazo de la prueba, no hace falta la ceremonia completa. Alcanza con:

1. **Pregunta sin tecnología.** Ejemplo: "¿qué pasa si mandan 10.000 usuarios?", no "¿qué valor pongo en `MaxDegreeOfParallelism`?".
2. **Dos o tres opciones concretas**, con lo que se gana y lo que se pierde.
3. **Una recomendación** y el motivo, atado al enunciado y a la ficha.
4. **Una fuente verificable** (documentación oficial, libro, release notes). Si no se puede verificar, `TBD`.
5. **Anotar la decisión** en la ficha, sección "Preguntas abiertas", o en la sección correspondiente del resumen.

No hace falta crear una carpeta `decisiones/` ni un ADR para esta POC. Las decisiones ya tomadas están en la ficha y el resumen; si una cambia, actualizá esos dos documentos.

## Dónde anotar

- Ficha: `/mnt/things/projects/backend-foundations/proyectos/prueba-usuarios-divisas/repos/users-currency-csharp-cqrs/ficha.md`
- Resumen: `/mnt/things/projects/backend-foundations/proyectos/prueba-usuarios-divisas/repos/users-currency-csharp-cqrs/resumen.md`
- Análisis nuevos, si hace falta: `.../users-currency-csharp-cqrs/analisis/<tema>.md`

## Fuentes

- Primero `nb` si está disponible (`nb_search`). Citar libro y página.
- Si no está, documentación oficial del paquete o del framework, con fecha.
- No inventes versiones, cifras ni citas. Lo que no se pueda verificar queda `TBD`.

## Límites

- No decidas por la persona: proponé una opción y explicá el porqué.
- Si la decisión cambia el stack o la arquitectura, frená y preguntá.
- No hagas commit de la decisión sin aprobación.
