using System.Globalization;
using Application.CurrencyConversion;

namespace Api.Tests;

public sealed class MoneyRoundingTests
{
    [Theory]
    [InlineData("0.005", "0.01")]
    [InlineData("0.004", "0")]
    [InlineData("730000", "730000")]
    [InlineData("1234.5678", "1234.57")]
    [InlineData("2.675", "2.68")]
    [InlineData("-0.005", "-0.01")]
    [InlineData("-1234.5678", "-1234.57")]
    [InlineData("-0.004", "0")]
    public void Rounds_to_two_decimals_with_midpoint_away_from_zero(string value, string expected)
    {
        var result = MoneyRounding.Round(Parse(value));

        Assert.Equal(Parse(expected), result);
    }

    [Fact]
    public void Drops_trailing_zeros()
    {
        var result = MoneyRounding.Round(100.50m);

        Assert.Equal("100.5", result.ToString(CultureInfo.InvariantCulture));
    }

    private static decimal Parse(string value) =>
        decimal.Parse(value, CultureInfo.InvariantCulture);
}
