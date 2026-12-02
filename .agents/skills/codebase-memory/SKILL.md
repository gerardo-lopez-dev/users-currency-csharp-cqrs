---
name: codebase-memory
description: "Consultar el grafo de código del repo con codebase-memory: proyectos indexados, símbolos, quién llama a quién, impacto y snippets. Claude usa las tools MCP; DeepSeek usa el CLI. Triggers: explorar, estructura, quién llama, impacto, símbolo, arquitectura, indexar, reindexar."
---

# codebase-memory en este repo

Proyecto indexado: **`users-currency-csharp-cqrs`**.

El repo arranca vacío: el primer índice puede no tener símbolos. Reindexá después del esqueleto, cuando existan los `.cs`.

## Claude Code (MCP)

Si están disponibles las tools `mcp__codebase-memory-mcp__*`:

1. `list_projects` — confirmar que el proyecto está.
2. `index_status` — frescura del índice.
3. `search_graph` — buscar por nombre, label o texto.
4. `trace_path` — quién llama o a quién llama.
5. `get_code_snippet` — leer la fuente exacta.
6. `check_index_coverage` — qué quedó fuera del índice.

## DeepSeek / DSH (CLI)

El servidor MCP no está montado en DSH; usá el CLI:

```bash
codebase-memory-mcp cli list_projects
codebase-memory-mcp cli index_status --project users-currency-csharp-cqrs
codebase-memory-mcp cli search_graph --project users-currency-csharp-cqrs --query "CreateUser" --limit 20
codebase-memory-mcp cli trace_path --project users-currency-csharp-cqrs --function-name "CreateUserHandler" --direction both --depth 2
codebase-memory-mcp cli get_code_snippet --project users-currency-csharp-cqrs --qualified-name "<el que devolvió search_graph>"
codebase-memory-mcp cli check_index_coverage --project users-currency-csharp-cqrs --paths src/Api/Program.cs
```

Para argumentos con arrays o comillas, usá `--args-file <archivo.json>` o `echo '<json>' | codebase-memory-mcp cli <tool>`.

Reindexar después del esqueleto:

```bash
codebase-memory-mcp cli index_repository --repo-path . --name users-currency-csharp-cqrs --mode fast
```

`--mode moderate` o `full` agregan similitud/semántica y tardan más.

## Flujo

1. `list_projects` / `index_status` antes de explorar.
2. Buscar candidatos con `search_graph`.
3. Confirmar relaciones con `trace_path`.
4. Leer la definición con `get_code_snippet`.
5. Cerrar con `check_index_coverage` sobre las rutas usadas.

## Límites

- El grafo es una ayuda, no la verdad: verificá con la fuente.
- No afirmes ausencia, impacto completo ni código muerto con un índice incompleto.
- No commitees `.codebase-memory/` si aparece; es artefacto local.
