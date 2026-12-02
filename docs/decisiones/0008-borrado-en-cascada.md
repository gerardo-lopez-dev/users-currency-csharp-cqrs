# 0008 — Borrado en cascada

## Contexto

`DELETE /users/{id}` tiene que borrar el usuario y sus direcciones. Hay que decidir si se borran, si se marcan o si queda basura.

## Alternativas

- **Borrado lógico** (`isActive = false`): no pierde datos y deja el email único ocupado para siempre, así que el mismo email no se puede volver a registrar.
- **Borrado manual de las direcciones** antes del usuario: funciona y hay que acordarse en cada camino de borrado.
- **Cascada en la base** (`ON DELETE CASCADE`): una sola operación y la base garantiza el resultado.

## Decisión

Cascada por clave foránea: la dirección es composición del usuario. `isActive` se sigue usando para desactivar sin borrar, con `PUT /users/{id}`.

## Porqué

- Una dirección no existe sin su usuario: si el usuario se borra, la dirección no tiene sentido.
- La cascada la garantiza SQLite, no el código de la aplicación.
- El borrado lógico y `isActive` serían dos formas de lo mismo, y la de `isActive` ya existe.

## Consecuencias

- El borrado es definitivo; no hay papelera.
- Un test de integración comprueba que después del `DELETE` no queden direcciones en la base.

## Dónde se ve

- `src/Application/Configurations/AddressConfiguration.cs`: `OnDelete(DeleteBehavior.Cascade)`.
- `src/Application/Users/Commands/DeleteUser/DeleteUser.cs`.
- `tests/Api.Tests/AddressesTests.cs`: cascada.
