# 0010 — Contenedor, health y CI

## Contexto

El SDK de .NET no es la única forma de levantar la API, y la entrega necesita una señal de salud y una verificación automática que no dependa de correr todo a mano.

## Alternativas

- **Solo `dotnet run`:** cero infraestructura; el evaluador necesita el SDK.
- **Contenedor con `Dockerfile`:** reproducible, sin SDK; hay que mantener la imagen.
- **Contenedor con `compose`:** además deja la base en un volumen y la configuración a la vista.
- **CI:** GitHub Actions con build y tests en cada push y PR.

## Decisión

`Dockerfile` multietapa (`sdk:10.0` → `aspnet:10.0`), `compose.yaml` con un servicio y un volumen para la base, `/health` con chequeo real de la base, y CI con `dotnet build -c Release` y `dotnet test -c Release` en push a `main` y en PR.

## Porqué

- La imagen publica en Release y expone 8080, el puerto por defecto de las imágenes de .NET.
- El compose corre en Development a propósito: así aplica migraciones y muestra Swagger al arrancar, que es lo que un evaluador necesita ver.
- El volumen `api-data` hace que la base sobreviva a `docker compose down` (sin `-v`).
- El healthcheck del contenedor pega en `/health`, que abre un contexto y hace `CanConnectAsync` contra la base: `200 Healthy` o `503 Unhealthy`.
- El puerto del host es `${API_PORT:-8080}`, así no choca con otro servicio de la máquina.

## Consecuencias

- La imagen instala `curl` solo para el healthcheck.
- Correr en Development dentro del contenedor es una decisión de POC: en producción no se migraría al arrancar.
- Es una sola instancia; SQLite en archivo no permite escalar horizontalmente.
- El CI tarda menos de un minuto porque la suite es corta.

## Dónde se ve

- `Dockerfile` y `.dockerignore`.
- `compose.yaml` y `.env.example`.
- `src/Api/Health/DatabaseHealthCheck.cs` y `src/Api/Program.cs`.
- `.github/workflows/ci.yml`.
