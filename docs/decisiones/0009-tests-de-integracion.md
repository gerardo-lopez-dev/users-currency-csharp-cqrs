# 0009 — Tests de integración

## Contexto

La entrega tiene que demostrar que los tres obligatorios del enunciado funcionan: paralelismo, `IDbContextFactory` y carga masiva. Hay que decidir qué se prueba y con qué.

## Alternativas

- **Unitarios con mocks:** rápidos; no prueban el pipeline, la base ni la configuración real.
- **Integración con `WebApplicationFactory` y SQLite en archivo temporal:** el mismo motor que la app, sin contenedores.
- **Testcontainers:** más fiel a producción y suma Docker a cada corrida.

## Decisión

xUnit v3 (`xunit.v3.mtp-v2` 4.0.3) con `WebApplicationFactory<Program>` y un archivo SQLite temporal por fábrica. **10 tests** de integración.

## Porqué

- `TestServer` levanta la API completa: filtros, MediatR, validación, EF Core y Problem Details.
- SQLite en archivo es el mismo motor que usa la app en desarrollo y en el contenedor; agregar Testcontainers no cambiaría nada.
- Cada `ApiFactory` usa su propio archivo y lo borra al terminar (`.db`, `-wal`, `-shm`), así los tests no comparten estado ni tocan la base de desarrollo.

## Consecuencias

- El `413` y el `429` quedan en prueba manual: `TestServer` no aplica el límite de Kestrel ni reproduce la concurrencia real.
- No hay tests unitarios de validadores ni de la conversión, que sería el paso siguiente.
- La suite tarda unos 3 segundos, así que el CI la corre en cada push y PR.

## Dónde se ve

- `tests/Api.Tests/ApiFactory.cs`: base temporal y limpieza.
- `tests/Api.Tests/`: usuarios, direcciones, divisas, conversión, carga masiva, health, seguridad y arranque.
- `.github/workflows/ci.yml`: `dotnet test -c Release`.
