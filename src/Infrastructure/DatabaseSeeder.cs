using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

/// <summary>
/// Siembra mínima de la base: PYG (tasa 1) y USD (tasa 7300, la del ejemplo del enunciado). Las
/// tasas son de ejemplo. No inserta si ya hay monedas, así que se puede llamar en cada arranque.
/// </summary>
public static class DatabaseSeeder
{
    public static DbContextOptionsBuilder Configure(DbContextOptionsBuilder options) =>
        options
            .UseSeeding((context, _) => Seed(context))
            .UseAsyncSeeding(
                (context, _, cancellationToken) => SeedAsync(context, cancellationToken)
            );

    private static void Seed(DbContext context)
    {
        if (context.Set<Currency>().Any())
        {
            return;
        }

        context.Set<Currency>().AddRange(CreateCurrencies());
        context.SaveChanges();
    }

    private static async Task SeedAsync(DbContext context, CancellationToken cancellationToken)
    {
        if (await context.Set<Currency>().AnyAsync(cancellationToken))
        {
            return;
        }

        context.Set<Currency>().AddRange(CreateCurrencies());
        await context.SaveChangesAsync(cancellationToken);
    }

    private static Currency[] CreateCurrencies() =>
        [
            new()
            {
                Code = "PYG",
                Name = "Guaraní paraguayo",
                RateToBase = 1m,
            },
            new()
            {
                Code = "USD",
                Name = "Dólar estadounidense",
                RateToBase = 7300m,
            },
        ];
}
