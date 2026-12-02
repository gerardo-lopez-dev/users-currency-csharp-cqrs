using System.Net;
using System.Net.Http.Json;
using Application.CurrencyConversion;

namespace Api.Tests;

public sealed class CurrencyConversionTests : IntegrationTest
{
    [Fact]
    public async Task Converts_between_seeded_currencies()
    {
        var ct = TestContext.Current.CancellationToken;

        Assert.Equal(730000m, (await ConvertAsync("USD", "PYG", 100m, ct)).ConvertedAmount);
        Assert.Equal(100m, (await ConvertAsync("PYG", "USD", 730000m, ct)).ConvertedAmount);
        Assert.Equal(0.17m, (await ConvertAsync("PYG", "USD", 1234m, ct)).ConvertedAmount);

        var missing = await Client.PostAsJsonAsync(
            "/currency/convert",
            new
            {
                fromCurrencyCode = "XXX",
                toCurrencyCode = "PYG",
                amount = 1m,
            },
            ct
        );
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        var invalid = await Client.PostAsJsonAsync(
            "/currency/convert",
            new
            {
                fromCurrencyCode = "USD",
                toCurrencyCode = "PYG",
                amount = 0m,
            },
            ct
        );
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    private async Task<ConvertCurrencyResponse> ConvertAsync(
        string from,
        string to,
        decimal amount,
        CancellationToken ct
    )
    {
        var response = await Client.PostAsJsonAsync(
            "/currency/convert",
            new
            {
                fromCurrencyCode = from,
                toCurrencyCode = to,
                amount,
            },
            ct
        );
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<ConvertCurrencyResponse>(ct))!;
    }
}
