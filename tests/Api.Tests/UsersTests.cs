using System.Net;
using System.Net.Http.Json;
using Application.Users;
using Microsoft.AspNetCore.Mvc;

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
            new
            {
                name = "Ana Torres Gómez",
                email = "ana.torres@test.com",
                isActive = false,
            },
            ct
        );
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var updated = await update.Content.ReadFromJsonAsync<UserDto>(ct);
        Assert.Equal("Ana Torres Gómez", updated!.Name);
        Assert.Equal("ana.torres@test.com", updated.Email);
        Assert.False(updated.IsActive);

        var partial = await Client.PutAsJsonAsync(
            $"/users/{user.Id}",
            new { name = "Solo el nombre" },
            ct
        );
        Assert.Equal(HttpStatusCode.BadRequest, partial.StatusCode);

        var delete = await Client.DeleteAsync($"/users/{user.Id}", ct);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var missing = await Client.GetAsync($"/users/{user.Id}", ct);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Concurrent_duplicate_email_is_a_conflict()
    {
        var ct = TestContext.Current.CancellationToken;

        // Otro pedido inserta el mismo email después de la verificación previa del handler. El
        // índice único falla y el manejador global tiene que devolver 409, no un 500.
        using var factory = new ApiFactory
        {
            Interceptors = [new DuplicateEmailInterceptor("race@test.com")],
        };
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-API-KEY", ApiKey);

        var response = await client.PostAsJsonAsync(
            "/users",
            new { name = "Carrera", email = "race@test.com" },
            ct
        );

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(ct);
        Assert.Equal(409, problem!.Status);
        Assert.Equal("Conflict", problem.Title);
    }
}
