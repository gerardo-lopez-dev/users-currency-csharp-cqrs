namespace Application.Currencies;

public sealed record CurrencyDto(int Id, string Code, string Name, decimal RateToBase);
