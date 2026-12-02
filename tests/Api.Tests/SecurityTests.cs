using System.Net;

namespace Api.Tests;

public sealed class SecurityTests : IntegrationTest
{
    [Fact]
    public async Task Missing_or_wrong_key_returns_401()
    {
        var ct = TestContext.Current.CancellationToken;

        using var anonymous = Factory.CreateClient();
        var missing = await anonymous.GetAsync("/users", ct);
        Assert.Equal(HttpStatusCode.Unauthorized, missing.StatusCode);

        using var wrong = Factory.CreateClient();
        wrong.DefaultRequestHeaders.Add("X-API-KEY", "wrong-key");
        var wrongKey = await wrong.GetAsync("/users", ct);
        Assert.Equal(HttpStatusCode.Unauthorized, wrongKey.StatusCode);

        var health = await anonymous.GetAsync("/health", ct);
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
    }
}
