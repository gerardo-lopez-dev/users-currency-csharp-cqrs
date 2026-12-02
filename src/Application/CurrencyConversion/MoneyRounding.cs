using System.Globalization;

namespace Application.CurrencyConversion;

/// <summary>
/// Redondeo de los montos convertidos: dos decimales con redondeo comercial (medio hacia arriba)
/// y sin ceros finales, para que 730000 no salga como 730000.00.
/// </summary>
public static class MoneyRounding
{
    public static decimal Round(decimal value)
    {
        var rounded = Math.Round(value, 2, MidpointRounding.AwayFromZero);

        return decimal.Parse(
            rounded.ToString("G29", CultureInfo.InvariantCulture),
            CultureInfo.InvariantCulture
        );
    }
}
