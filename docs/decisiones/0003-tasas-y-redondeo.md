# 0003 — Tasas de ejemplo y redondeo

## Contexto

La conversión necesita tasas por moneda y una regla de redondeo. El enunciado trae un ejemplo con dos monedas y un resultado redondo: 100 USD → 730.000 PYG.

## Alternativas

- **Tasas reales por una API externa:** más fieles y suman una dependencia, una clave y una falla más.
- **Tasas fijas de ejemplo:** sin dependencias, suficiente para la prueba.
- **Redondeo a dos decimales con `AwayFromZero`** (comercial) o **con `ToEven`** (bancario, el de .NET por defecto).

## Decisión

- Siembra con **PYG tasa 1** y **USD tasa 7300**, las del ejemplo del enunciado. Son tasas de ejemplo, no cotizaciones.
- `convertedAmount` se redondea a **dos decimales con `MidpointRounding.AwayFromZero`** y se muestran **sin ceros finales**: 100 USD → `730000`, no `730000.00`.

## Porqué

- Con tasas fijas la prueba es reproducible y no depende de la red.
- `AwayFromZero` es el redondeo que espera cualquiera que lea «dos decimales»; `ToEven` sorprende en los empates.
- Sin ceros finales el ejemplo del enunciado se lee igual que en el PDF.

## Consecuencias

- Las tasas hay que actualizarlas si se quisiera usar en serio.
- A dos decimales, los montos chicos pierden precisión: 1.234 PYG → USD da 0,17.
- La siembra no inserta si ya hay monedas, así que se puede llamar en cada arranque.

## Dónde se ve

- `src/Infrastructure/DatabaseSeeder.cs`: PYG y USD.
- `src/Application/CurrencyConversion/MoneyRounding.cs`: el redondeo, aislado para poder testearlo.
- `tests/Api.Tests/MoneyRoundingTests.cs`: los empates, los negativos y los ceros finales.
- `tests/Api.Tests/CurrencyConversionTests.cs`: 100 USD → 730000, 730000 PYG → 100 y 1234 PYG → 0.17.
