# Backlog

Lo que falta de este repo y lo que ya se hizo. Cómo se trabaja cada historia está en [AGENTS.md](../AGENTS.md); el qué y el porqué de las decisiones, en [docs/decisiones](decisiones/README.md).

## Cómo se usa

- **Orden:** las historias `Pendiente` se hacen en el orden en que aparecen.
- **Estados:** `Pendiente`, `En curso`, `Hecho`.
- **Número:** una historia pendiente no lleva número. Al empezar se le da el siguiente `NNNN`, que es el de la rama (`<tipo>/NNNN-<verbo>-<tema>`), y se marca `En curso`.
- **Cierre:** en el último commit de la rama, la historia pasa a `Hecho` con el enlace al PR. El merge lo hace la persona después.
- **Tipos:** `Usuario` (lo que ve quien usa la API) o `Técnica` (infraestructura, tests, documentación).

## Hecho

| NNNN | Historia | PR | Rama |
|---|---|---|---|
| 0001 | Usuarios: CRUD, API key, validación y Problem Details | [#1](https://github.com/gerardo-lopez-dev/users-currency-csharp-cqrs/pull/1) | `feat/users-crud` (anterior a esta convención) |
| 0002 | Direcciones: CRUD con borrado en cascada | [#3](https://github.com/gerardo-lopez-dev/users-currency-csharp-cqrs/pull/3), que reemplaza al #2 | `feat/0002-add-addresses` |
| 0003 | Reglas de ramas y backlog | [#4](https://github.com/gerardo-lopez-dev/users-currency-csharp-cqrs/pull/4) | `docs/0003-add-branch-workflow` |
| 0004 | Divisas y conversión ([plan](plans/0004-divisas-y-conversion.md)) | [#7](https://github.com/gerardo-lopez-dev/users-currency-csharp-cqrs/pull/7) | `feat/0004-add-currencies` |
| 0005 | Carga masiva de usuarios ([plan](plans/0005-carga-masiva.md)) | [#8](https://github.com/gerardo-lopez-dev/users-currency-csharp-cqrs/pull/8) | `feat/0005-add-bulk-users` |
| 0006 | Tests de integración ([plan](plans/0006-tests-de-integracion.md)) | [#9](https://github.com/gerardo-lopez-dev/users-currency-csharp-cqrs/pull/9) | `test/0006-add-integration-tests` |
| 0007 | README de entrega ([plan](plans/0007-readme-de-entrega.md)) | [#10](https://github.com/gerardo-lopez-dev/users-currency-csharp-cqrs/pull/10) | `docs/0007-add-readme` |
| 0008 | Compose, health real y CI ([plan](plans/0008-compose-health-ci.md)) | [#11](https://github.com/gerardo-lopez-dev/users-currency-csharp-cqrs/pull/11) | `feat/0008-add-compose-health-ci` |
| 0012 | Pulido de la documentación de entrega | [#14](https://github.com/gerardo-lopez-dev/users-currency-csharp-cqrs/pull/14) | `docs/0012-polish-delivery-docs` |


## En curso

### 0013. Decisiones, CQRS y carga masiva documentados

- **Tipo:** `Técnica`
- **Historia:** como evaluador quiero entender el porqué de cada decisión, cómo funcionan el CQRS y la carga masiva, y qué parte hizo la IA.
- **Alcance:** `docs/decisiones/` (índice y doce registros), `docs/cqrs.md`, `docs/carga-masiva.md`, `docs/README.md` y la sección de documentación del README.
- **Plan:** [`plans/0013-decisiones-cqrs-y-bulk.md`](plans/0013-decisiones-cqrs-y-bulk.md).
- **Estado:** `En curso`, en `docs/0013-add-decision-docs`.

## Decisiones cerradas

- Acceso de los evaluadores: decidido el 2026-12-02, el repo es público (ficha, pregunta 14).
