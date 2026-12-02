namespace Domain;

public sealed class Currency
{
    private Currency() { }

    public Currency(string code, string name, decimal rateToBase)
    {
        if (rateToBase <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(rateToBase),
                rateToBase,
                "La tasa contra la base debe ser mayor que cero."
            );
        }

        Code = code;
        Name = name;
        RateToBase = rateToBase;
    }

    public int Id { get; private set; }

    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public decimal RateToBase { get; private set; }
}
