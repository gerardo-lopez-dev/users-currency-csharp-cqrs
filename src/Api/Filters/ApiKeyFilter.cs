using System.Security.Cryptography;
using System.Text;

namespace Api.Filters;

/// <summary>
/// Exige <c>X-API-KEY</c> y la compara en tiempo constante. <c>/health</c> queda fuera del grupo.
/// </summary>
public sealed class ApiKeyFilter(IConfiguration configuration) : IEndpointFilter
{
    public const string HeaderName = "X-API-KEY";

    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next
    )
    {
        var expected = configuration["ApiKey:Value"];
        var provided = context.HttpContext.Request.Headers[HeaderName].ToString();

        if (!Matches(expected, provided))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Unauthorized",
                detail: $"Falta {HeaderName} o no coincide."
            );
        }

        return await next(context);
    }

    private static bool Matches(string? expected, string provided)
    {
        if (string.IsNullOrEmpty(expected) || string.IsNullOrEmpty(provided))
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(provided)
        );
    }
}
