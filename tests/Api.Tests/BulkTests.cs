using System.Net;
using System.Net.Http.Json;
using Application;
using Application.Users.Commands.BulkCreateUsers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Api.Tests;

public sealed class BulkTests : IntegrationTest
{
    [Fact]
    public async Task Creates_valid_users_and_hashes_passwords()
    {
        var ct = TestContext.Current.CancellationToken;

        var response = await Client.PostAsJsonAsync(
            "/users/bulk",
            new
            {
                users = new object[]
                {
                    new
                    {
                        name = "Bulk Ana",
                        email = "bulk.ana@test.com",
                        password = "Password123!",
                    },
                    new { name = "Bulk Luis", email = "bulk.luis@test.com" },
                },
            },
            ct
        );
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<BulkCreateUsersResult>(ct);
        Assert.Equal(2, result!.Total);
        Assert.Equal(2, result.Created);
        Assert.Equal(0, result.Failed);

        var body = await response.Content.ReadAsStringAsync(ct);
        Assert.DoesNotContain("password", body, StringComparison.OrdinalIgnoreCase);

        await using var db = await Factory
            .Services.GetRequiredService<IDbContextFactory<AppDbContext>>()
            .CreateDbContextAsync(ct);

        var ana = await db.Users.SingleAsync(user => user.Email == "bulk.ana@test.com", ct);
        Assert.NotNull(ana.PasswordHash);
        Assert.NotEqual("Password123!", ana.PasswordHash);
    }

    [Fact]
    public async Task Reports_failures_per_item()
    {
        var ct = TestContext.Current.CancellationToken;

        var existing = await Client.PostAsJsonAsync(
            "/users",
            new { name = "Existente", email = "exists@test.com" },
            ct
        );
        Assert.Equal(HttpStatusCode.Created, existing.StatusCode);

        var response = await Client.PostAsJsonAsync(
            "/users/bulk",
            new
            {
                users = new object[]
                {
                    new { name = "Ok", email = "ok@test.com" },
                    new { name = "Repetido", email = "ok@test.com" },
                    new { name = "Invalido", email = "no-es-email" },
                    new { name = "Existente", email = "exists@test.com" },
                },
            },
            ct
        );
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<BulkCreateUsersResult>(ct);
        Assert.Equal(4, result!.Total);
        Assert.Equal(1, result.Created);
        Assert.Equal(3, result.Failed);
        Assert.Equal([1, 2, 3], result.Errors.Select(error => error.Index));
        Assert.Contains(result.Errors, error =>
            error.Reason.Contains("repetido", StringComparison.OrdinalIgnoreCase)
        );
        Assert.Contains(result.Errors, error =>
            error.Reason.Contains("formato", StringComparison.OrdinalIgnoreCase)
        );
        Assert.Contains(result.Errors, error =>
            error.Reason.Contains("Ya existe", StringComparison.Ordinal)
        );
    }

    [Fact]
    public async Task Rejects_empty_batch()
    {
        var ct = TestContext.Current.CancellationToken;

        var response = await Client.PostAsJsonAsync(
            "/users/bulk",
            new { users = Array.Empty<object>() },
            ct
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
