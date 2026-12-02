using System.Net;
using System.Net.Http.Json;
using Application.Users;

namespace Api.Tests;

public sealed class UsersTests : IntegrationTest
{
    [Fact]
    public async Task Users_crud_roundtrip()
    {
        var ct = TestContext.Current.CancellationToken;

        var create = await Client.PostAsJsonAsync(
            "/users",
            new { name = "Ana Torres", email = "ana.torres@test.com" },
            ct
        );
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);

        var user = await create.Content.ReadFromJsonAsync<UserDto>(ct);
        Assert.NotNull(user);
        Assert.Equal($"/users/{user!.Id}", create.Headers.Location?.OriginalString);
        Assert.True(user.IsActive);

        var body = await create.Content.ReadAsStringAsync(ct);
        Assert.DoesNotContain("password", body, StringComparison.OrdinalIgnoreCase);

        var get = await Client.GetAsync($"/users/{user.Id}", ct);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);

        var list = await Client.GetFromJsonAsync<List<UserDto>>("/users", ct);
        Assert.Single(list!);

        var update = await Client.PutAsJsonAsync(
            $"/users/{user.Id}",
            new { name = "Ana Torres Gómez", isActive = false },
            ct
        );
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var updated = await update.Content.ReadFromJsonAsync<UserDto>(ct);
        Assert.Equal("Ana Torres Gómez", updated!.Name);
        Assert.False(updated.IsActive);

        var delete = await Client.DeleteAsync($"/users/{user.Id}", ct);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var missing = await Client.GetAsync($"/users/{user.Id}", ct);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }
}
