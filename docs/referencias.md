# Referencias

Bibliografía citada en las decisiones. Las citas completas viven en los ADR; acá quedan juntas para no cargar el README.

- **Microsoft**, *.NET Microservices: Architecture for Containerized .NET Applications*, v7.0, p. 200. Describe CQRS como «the simplest CQRS approach, which consists of just separating the queries from the commands», con un modelo por lado y «not necessarily a different database». Se cita en la [0004](decisiones/0004-una-base-dos-contextos.md).
- **Millett, S. y Tune, N.**, *Patterns, Principles and Practices of Domain-Driven Design*, p. 725. CQRS «does not prescribe frameworks, multiple databases» y no exige consistencia eventual. Se cita en la [0004](decisiones/0004-una-base-dos-contextos.md).
- **Richardson, C.**, *Microservices Patterns*, p. 233. CQRS con una base de lectura propia y sincronización por eventos: escala lecturas a costa de consistencia eventual. Se evaluó y descartó en la [0004](decisiones/0004-una-base-dos-contextos.md).
- **Smith, J. P.**, *EF Core in Action*, p. 496. Variante de CQRS con modelos de lectura separados. Se evaluó y descartó en la [0004](decisiones/0004-una-base-dos-contextos.md).
- **OWASP**, *Password Storage Cheat Sheet*. PBKDF2-HMAC-SHA512 con 210.000 iteraciones como mínimo razonable. Se cita en la [0002](decisiones/0002-contrasena-opcional.md).
