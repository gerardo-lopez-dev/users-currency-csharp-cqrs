# 0001 — MediatR 12.5.0 y la licencia

## Contexto

El enunciado pide CQRS con comandos y consultas separados, pero no nombra ninguna librería. Había que elegir cómo se despachan los mensajes y qué versión se fija.

## Alternativas

- **Handlers propios:** una interfaz y un registro por comando, sin dependencias. Se gana control total; se pierde la pieza que el mercado ya conoce y los behaviors transversales salen a mano.
- **MediatR:** es la librería más usada para CQRS en .NET. Se gana eso y el pipeline de behaviors; se pierde una dependencia y hay que mirar la licencia.
- **Wolverine u otra infraestructura de mensajería:** trae outbox y transporte, que esta POC no necesita.

## Decisión

MediatR **12.5.0**.

## Porqué

Es la última versión con licencia **Apache-2.0** (abril de 2025). Desde la 13 la licencia es dual (RPL-1.5 o comercial) y el arranque exige `cfg.LicenseKey`; fijar la 12.5.0 evita una clave, una duda legal en un banco y un paso más en `Program.cs`.

## Consecuencias

- Actualizar a la 13 o superior obliga a decidir licencia y configurar la clave.
- MediatR es en proceso: no hay outbox ni transporte, así que la entrega no es atómica entre servicios. En esta POC no hay otros servicios.
- El pipeline queda abierto para behaviors; hoy solo se usa el de validación.

## Dónde se ve

- `Directory.Packages.props`: `MediatR` 12.5.0.
- `src/Api/Program.cs`: `AddMediatR` y `AddOpenBehavior(typeof(ValidationBehavior<,>))`.
- `src/Application/**`: comandos, consultas y handlers.
