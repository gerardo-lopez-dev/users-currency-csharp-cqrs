# Prueba manual paso a paso

Guía para probar la API a mano con `curl`. Cada paso dice qué esperar.

## Datos de la prueba

| Dato | Valor |
|---|---|
| URL base | `http://localhost:8088` (compose con `API_PORT=8088`; por defecto `8080`) |
| Swagger | `http://localhost:8088/swagger` |
| OpenAPI | `http://localhost:8088/openapi/v1.json` |
| API key | `dev-only-change-me` (cabecera `X-API-KEY`) |

### Probar desde Swagger

1. Abrí `http://localhost:8088/swagger`.
2. Botón **Authorize** (candado, arriba a la derecha).
3. En `ApiKey (apiKey)` → campo *Value*: `dev-only-change-me` → **Authorize** → **Close**.
4. En cualquier endpoint: **Try it out** → **Execute**. Sin el paso 3 devuelve `401`.

Los pasos de abajo usan `curl`; sirven igual en Swagger con los mismos cuerpos.

## Levantar

```bash
API_KEY=dev-only-change-me API_PORT=8088 docker compose up --build -d
```

Bajar: `API_KEY=x docker compose down` (con `-v` borra también la base).

Variables para copiar y pegar:

```bash
B=http://localhost:8088
K='X-API-KEY: dev-only-change-me'
J='Content-Type: application/json'
```

## 1. Salud y clave

| Paso | Comando | Espera |
|---|---|---|
| 1.1 | `curl -i $B/health` | `200 Healthy`, sin clave |
| 1.2 | `curl -i $B/users` | `401` (falta la clave) |
| 1.3 | `curl -i -H 'X-API-KEY: mala' $B/users` | `401` |
| 1.4 | `curl -i -H "$K" $B/users` | `200` con `[]` o la lista |

## 2. Usuarios (U1–U5)

```bash
# 2.1 crear -> 201 + Location: /users/{id}
curl -i -X POST $B/users -H "$K" -H "$J" -d '{"name":"Ana Gómez","email":"ana@test.com"}'
```

| Paso | Comando | Espera |
|---|---|---|
| 2.2 | Repetir 2.1 | `409` (email repetido) |
| 2.3 | `curl -i -X POST $B/users -H "$K" -H "$J" -d '{"name":"","email":"no-es-email"}'` | `400` con Problem Details |
| 2.4 | `curl -i -H "$K" $B/users/1` | `200` con el usuario (usá el id del paso 2.1) |
| 2.5 | `curl -i -H "$K" $B/users/99999` | `404` |
| 2.6 | `curl -i -X PUT $B/users/1 -H "$K" -H "$J" -d '{"name":"Ana G.","email":"ana@test.com","isActive":false}'` | `200` con los cambios |
| 2.7 | `curl -H "$K" "$B/users?isActive=false"` | lista solo inactivos |
| 2.8 | `curl -H "$K" "$B/users?isActive=true"` | lista solo activos |

## 3. Direcciones (D1–D4)

Reemplazá `1` por el id del usuario del paso 2.1.

```bash
# 3.1 crear -> 201
curl -i -X POST $B/users/1/addresses -H "$K" -H "$J" \
  -d '{"street":"Calle Falsa 123","city":"Asunción","country":"Paraguay","zipCode":"9999"}'
```

| Paso | Comando | Espera |
|---|---|---|
| 3.2 | `curl -H "$K" $B/users/1/addresses` | lista con la dirección |
| 3.3 | `curl -i -X PUT $B/addresses/1 -H "$K" -H "$J" -d '{"street":"Av. Mcal. López 500","city":"Asunción","country":"Paraguay","zipCode":"1234"}'` | `200` con los cambios |
| 3.4 | `curl -i -X POST $B/users/99999/addresses -H "$K" -H "$J" -d '{"street":"x","city":"x","country":"x","zipCode":"1"}'` | `404` (el usuario no existe) |
| 3.5 | `curl -i -X DELETE $B/addresses/1 -H "$K"` | `204` |
| 3.6 | Crear otra dirección (3.1) y luego `curl -i -X DELETE $B/users/1 -H "$K"` | `204` |
| 3.7 | `curl -i -H "$K" $B/users/1/addresses` | `404`: el usuario y sus direcciones ya no existen (cascada) |

## 4. Divisas (C1–C3)

| Paso | Comando | Espera |
|---|---|---|
| 4.1 | `curl -H "$K" $B/currencies` | PYG (tasa 1) y USD (tasa 7300) |
| 4.2 | `curl -i -X POST $B/currencies -H "$K" -H "$J" -d '{"code":"EUR","name":"Euro","rateToBase":8000}'` | `201` |
| 4.3 | Repetir 4.2 | `409` (código repetido) |
| 4.4 | `curl -X POST $B/currency/convert -H "$K" -H "$J" -d '{"fromCurrencyCode":"USD","toCurrencyCode":"PYG","amount":100}'` | `convertedAmount: 730000` |
| 4.5 | `curl -X POST $B/currency/convert -H "$K" -H "$J" -d '{"fromCurrencyCode":"PYG","toCurrencyCode":"USD","amount":100000}'` | `13.7` (redondeo a 2 decimales) |
| 4.6 | `curl -i -X POST $B/currency/convert -H "$K" -H "$J" -d '{"fromCurrencyCode":"XXX","toCurrencyCode":"PYG","amount":1}'` | `404` |

## 5. Carga masiva

```bash
# 5.1 archivo de ejemplo (4 usuarios) -> {"total":4,"created":4,"failed":0,"errors":[]}
curl -X POST $B/users/bulk -H "$K" -H "$J" --data @sample-data/bulk_users_test.json
```

| Paso | Comando | Espera |
|---|---|---|
| 5.2 | Repetir 5.1 | `created:0`, `failed:4` (emails ya existen) |
| 5.3 | `curl -i -X POST $B/users/bulk -H "$K" -H "$J" -d '{"users":[]}'` | `400` |
| 5.4 | `curl -X POST $B/users/bulk -H "$K" -H "$J" -d '{"users":[{"name":"Ok","email":"ok@test.com"},{"name":"Mal","email":"nope"},{"name":"Ok2","email":"ok@test.com"}]}'` | `created:1`, `failed:2` con el motivo de cada uno |

Los topes (más de 1.000 ítems → `400`, cuerpo de más de 5 MB → `413`, dos cargas a la vez → `429`) los cubre el script del punto 6.

## 6. Todo de una vez

```bash
python3 scripts/e2e.py --base-url http://localhost:8088 --api-key dev-only-change-me
```

Recorre todos los endpoints y los topes. Termina en `All good.` con código 0. Borra los usuarios que crea; las monedas de prueba quedan.
