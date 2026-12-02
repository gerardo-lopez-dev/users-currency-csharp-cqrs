using Microsoft.AspNetCore.Hosting;

namespace Api.Tests;

public sealed class StartupTests
{
    [Fact]
    public void Production_with_test_key_fails()
    {
        using var factory = new ApiFactory();
        using var production = factory.WithWebHostBuilder(builder =>
            builder.UseEnvironment("Production")
        );

        var exception = Record.Exception(() => production.CreateClient());

        Assert.NotNull(exception);
        Assert.Contains("ApiKey__Value", exception!.ToString(), StringComparison.Ordinal);
    }
}
