using Application.Common.Exceptions;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.CurrencyConversion;

public sealed record ConvertCurrencyQuery(
    string FromCurrencyCode,
    string ToCurrencyCode,
    decimal Amount
) : IRequest<ConvertCurrencyResponse>;

public sealed record ConvertCurrencyResponse(
    string FromCurrency,
    string ToCurrency,
    decimal OriginalAmount,
    decimal ConvertedAmount
);

public sealed class ConvertCurrencyHandler(AppReadDbContextFactory readContextFactory)
    : IRequestHandler<ConvertCurrencyQuery, ConvertCurrencyResponse>
{
    public async Task<ConvertCurrencyResponse> Handle(
        ConvertCurrencyQuery request,
        CancellationToken cancellationToken
    )
    {
        var fromCode = Normalize(request.FromCurrencyCode);
        var toCode = Normalize(request.ToCurrencyCode);

        var fromTask = LoadCurrencyAsync(fromCode, cancellationToken);
        var toTask = LoadCurrencyAsync(toCode, cancellationToken);

        await Task.WhenAll(fromTask, toTask);

        var from = await fromTask
            ?? throw new NotFoundException($"No existe la moneda {fromCode}.");

        var to = await toTask ?? throw new NotFoundException($"No existe la moneda {toCode}.");

        var baseAmount = request.Amount * from.RateToBase;
        var convertedAmount = Round(baseAmount / to.RateToBase);

        return new ConvertCurrencyResponse(from.Code, to.Code, request.Amount, convertedAmount);
    }

    private async Task<Domain.Currency?> LoadCurrencyAsync(
        string code,
        CancellationToken cancellationToken
    )
    {
        await using var db = readContextFactory.CreateDbContext();

        return await db
            .Currencies.AsNoTracking()
            .SingleOrDefaultAsync(currency => currency.Code == code, cancellationToken);
    }

    private static string Normalize(string code) => code.Trim().ToUpperInvariant();

    /// <summary>
    /// Dos decimales con redondeo comercial (medio hacia arriba) y sin ceros finales, para que
    /// 730000 no salga como 730000.00.
    /// </summary>
    private static decimal Round(decimal value)
    {
        var rounded = Math.Round(value, 2, MidpointRounding.AwayFromZero);

        return decimal.Parse(
            rounded.ToString("G29", System.Globalization.CultureInfo.InvariantCulture),
            System.Globalization.CultureInfo.InvariantCulture
        );
    }
}

public sealed class ConvertCurrencyValidator : AbstractValidator<ConvertCurrencyQuery>
{
    public ConvertCurrencyValidator()
    {
        RuleFor(query => query.FromCurrencyCode)
            .NotEmpty()
            .WithMessage("La moneda de origen es obligatoria.");

        RuleFor(query => query.ToCurrencyCode)
            .NotEmpty()
            .WithMessage("La moneda de destino es obligatoria.");

        RuleFor(query => query.Amount)
            .GreaterThan(0)
            .WithMessage("El monto debe ser mayor que cero.");
    }
}
