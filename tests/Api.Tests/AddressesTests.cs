using System.Net;
using System.Net.Http.Json;
using Application;
using Application.Addresses;
using Application.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Api.Tests;

public sealed class AddressesTests : IntegrationTest
{
    [Fact]
    public async Task Deleting_user_cascades_addresses()
    {
        var ct = TestContext.Current.CancellationToken;

        var userResponse = await Client.PostAsJsonAsync(
            "/users",
            new { name = "Luis Duarte", email = "luis.duarte@test.com" },
            ct
        );
        Assert.Equal(HttpStatusCode.Created, userResponse.StatusCode);
        var user = await userResponse.Content.ReadFromJsonAsync<UserDto>(ct);

        var create = await Client.PostAsJsonAsync(
            $"/users/{user!.Id}/addresses",
            new
            {
                street = "Calle Falsa 123",
                city = "Asunción",
                country = "Paraguay",
                zipCode = "9999",
            },
            ct
        );
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Equal($"/users/{user.Id}/addresses", create.Headers.Location?.OriginalString);

        var addresses = await Client.GetFromJsonAsync<List<AddressDto>>(
            $"/users/{user.Id}/addresses",
            ct
        );
        Assert.Single(addresses!);

        var delete = await Client.DeleteAsync($"/users/{user.Id}", ct);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        await using var db = await Factory
            .Services.GetRequiredService<IDbContextFactory<AppDbContext>>()
            .CreateDbContextAsync(ct);

        Assert.Equal(0, await db.Addresses.CountAsync(ct));

        var gone = await Client.GetAsync($"/users/{user.Id}/addresses", ct);
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
    }
}
