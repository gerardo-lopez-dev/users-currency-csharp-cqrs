using System.Net;
using System.Net.Http.Json;
using Application.Currencies;

namespace Api.Tests;

public sealed class CurrenciesTests : IntegrationTest
{
    [Fact]
    public async Task Seeded_currencies_and_create()
    {
        var ct = TestContext.Current.CancellationToken;

        var seeded = await Client.GetFromJsonAsync<List<CurrencyDto>>("/currencies", ct);
        Assert.NotNull(seeded);
        Assert.Equal(["PYG", "USD"], seeded!.Select(currency => currency.Code));

        var create = await Client.PostAsJsonAsync(
            "/currencies",
            new
            {
                code = "eur",
                name = "Euro",
                rateToBase = 8000,
            },
            ct
        );
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Equal("/currencies", create.Headers.Location?.OriginalString);

        var currency = await create.Content.ReadFromJsonAsync<CurrencyDto>(ct);
        Assert.Equal("EUR", currency!.Code);

        var duplicate = await Client.PostAsJsonAsync(
            "/currencies",
            new
            {
                code = "EUR",
                name = "Euro",
                rateToBase = 8000,
            },
            ct
        );
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }
}
