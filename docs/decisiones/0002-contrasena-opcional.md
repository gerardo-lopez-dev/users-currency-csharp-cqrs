# 0002 — Contraseña opcional y hasheada

## Contexto

El enunciado pide una contraseña en la tabla de usuarios, pero sus dos ejemplos —el `POST /users` y el JSON de la carga masiva— no la traen. Si fuera obligatoria, los ejemplos del propio enunciado darían `400`.

## Alternativas

- **Obligatoria:** cumple la tabla al pie de la letra y rompe los ejemplos.
- **Opcional y en texto plano:** no rompe nada y es un error de seguridad.
- **Opcional y hasheada:** se acepta cuando viene y se guarda con hash; nunca se devuelve.

## Decisión

`password` es **opcional** en el alta y en la carga masiva. Si viene, se valida (entre 8 y 100 caracteres) y se hashea con `PasswordHasher<User>` configurado a **210.000 iteraciones**.

## Porqué

- Los ejemplos del enunciado funcionan tal cual.
- `PasswordHasher<T>` viene con ASP.NET Core (`Microsoft.Extensions.Identity.Core`) y no suma dependencias. Usa PBKDF2-HMAC-SHA512 con sal de 128 bits.
- OWASP pide 210.000 iteraciones para PBKDF2-HMAC-SHA512; el valor por defecto de .NET es 100.000, así que se sube.
- Argon2id sería mejor, pero en .NET necesita una librería de terceros.

## Consecuencias

- Un usuario sin contraseña no puede autenticarse. En esta POC no hay login, así que no cambia nada.
- El hash nunca sale en las respuestas: los DTO no lo incluyen.
- La contraseña viaja en el cuerpo del pedido; en producción eso exige HTTPS.

## Dónde se ve

- `src/Application/Users/Commands/CreateUser/CreateUser.cs`: validación y hash.
- `src/Application/Users/Commands/BulkCreateUsers/BulkCreateUsers.cs`: misma regla en el lote.
- `src/Api/Program.cs`: `PasswordHasherOptions.IterationCount = 210_000`.
- `src/Application/Users/UserDto.cs`: sin `PasswordHash`.
