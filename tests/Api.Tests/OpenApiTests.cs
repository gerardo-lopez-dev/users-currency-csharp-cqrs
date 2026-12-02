using System.Text.Json;

namespace Api.Tests;

public sealed class OpenApiTests : IntegrationTest
{
    [Fact]
    public async Task Document_declares_the_real_status_codes_for_every_operation()
    {
        var ct = TestContext.Current.CancellationToken;

        using var document = JsonDocument.Parse(
            await Client.GetStringAsync("/openapi/v1.json", ct)
        );
        var paths = document.RootElement.GetProperty("paths");

        AssertCodes(paths, "/users", "get", ["200", "401"]);
        AssertCodes(paths, "/users", "post", ["201", "400", "401", "409"]);
        AssertCodes(paths, "/users/{id}", "get", ["200", "401", "404"]);
        AssertCodes(paths, "/users/{id}", "put", ["200", "400", "401", "404", "409"]);
        AssertCodes(paths, "/users/{id}", "delete", ["204", "401", "404"]);
        AssertCodes(paths, "/users/{userId}/addresses", "get", ["200", "401", "404"]);
        AssertCodes(paths, "/users/{userId}/addresses", "post", ["201", "400", "401", "404"]);
        AssertCodes(paths, "/addresses/{id}", "put", ["200", "400", "401", "404"]);
        AssertCodes(paths, "/addresses/{id}", "delete", ["204", "401", "404"]);
        AssertCodes(paths, "/currencies", "get", ["200", "401"]);
        AssertCodes(paths, "/currencies", "post", ["201", "400", "401", "409"]);
        AssertCodes(paths, "/currency/convert", "post", ["200", "400", "401", "404"]);
        AssertCodes(paths, "/users/bulk", "post", ["200", "400", "401", "413", "429"]);
    }

    private static void AssertCodes(
        JsonElement paths,
        string path,
        string method,
        string[] expected
    )
    {
        var responses = paths.GetProperty(path).GetProperty(method).GetProperty("responses");

        var actual = responses.EnumerateObject().Select(property => property.Name).ToArray();

        Assert.Equal(expected.Order().ToArray(), actual.Order().ToArray());
    }
}
