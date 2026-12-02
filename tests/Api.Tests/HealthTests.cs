using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Api.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>;

public sealed class HealthTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Health_returns_ok()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
