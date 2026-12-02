using Domain;

namespace Application.Currencies;

public static class CurrencyMappings
{
    public static CurrencyDto ToDto(this Currency currency) =>
        new(currency.Id, currency.Code, currency.Name, currency.RateToBase);
}
