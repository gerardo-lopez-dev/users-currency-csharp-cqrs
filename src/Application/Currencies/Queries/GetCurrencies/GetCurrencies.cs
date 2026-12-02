using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Currencies.Queries.GetCurrencies;

public sealed record GetCurrenciesQuery : IRequest<IReadOnlyList<CurrencyDto>>;

public sealed class GetCurrenciesHandler(AppReadDbContextFactory readContextFactory)
    : IRequestHandler<GetCurrenciesQuery, IReadOnlyList<CurrencyDto>>
{
    public async Task<IReadOnlyList<CurrencyDto>> Handle(
        GetCurrenciesQuery request,
        CancellationToken cancellationToken
    )
    {
        await using var db = readContextFactory.CreateDbContext();

        return await db
            .Currencies.AsNoTracking()
            .OrderBy(currency => currency.Code)
            .Select(currency => new CurrencyDto(
                currency.Id,
                currency.Code,
                currency.Name,
                currency.RateToBase
            ))
            .ToListAsync(cancellationToken);
    }
}
