namespace Api.Contracts;

public sealed record CreateCurrencyRequest(string Code, string Name, decimal RateToBase);

public sealed record ConvertRequest(string FromCurrencyCode, string ToCurrencyCode, decimal Amount);
