using Application.Common;
using Application.Common.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Errors;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        var (status, title, detail, errors) = exception switch
        {
            ValidationException validation => (
                StatusCodes.Status400BadRequest,
                "Bad Request",
                "Uno o más campos no son válidos.",
                BuildErrors(validation)
            ),
            NotFoundException notFound => (
                StatusCodes.Status404NotFound,
                "Not Found",
                notFound.Message,
                (Dictionary<string, string[]>?)null
            ),
            ConflictException conflict => (
                StatusCodes.Status409Conflict,
                "Conflict",
                conflict.Message,
                (Dictionary<string, string[]>?)null
            ),
            DbUpdateException update when SqliteErrors.IsUniqueViolation(update) => (
                StatusCodes.Status409Conflict,
                "Conflict",
                "Ya existe un registro con ese valor único.",
                (Dictionary<string, string[]>?)null
            ),
            BadHttpRequestException badRequest => (
                badRequest.StatusCode,
                badRequest.StatusCode == StatusCodes.Status413PayloadTooLarge
                    ? "Payload Too Large"
                    : "Bad Request",
                badRequest.StatusCode == StatusCodes.Status413PayloadTooLarge
                    ? "El cuerpo del pedido supera el tamaño permitido."
                    : "El cuerpo del pedido no es válido.",
                (Dictionary<string, string[]>?)null
            ),
            _ => (0, string.Empty, string.Empty, (Dictionary<string, string[]>?)null),
        };

        if (status == 0)
        {
            logger.LogError(exception, "Error no controlado.");
            return false;
        }

        logger.LogInformation(
            "Pedido rechazado con {Status}: {Message}",
            status,
            exception.Message
        );

        httpContext.Response.StatusCode = status;

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path,
        };

        problem.Extensions["traceId"] = httpContext.TraceIdentifier;

        if (errors is not null)
        {
            problem.Extensions["errors"] = errors;
        }

        await httpContext.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: "application/problem+json",
            cancellationToken
        );

        return true;
    }

    private static Dictionary<string, string[]> BuildErrors(ValidationException exception) =>
        exception
            .Errors.GroupBy(failure => failure.PropertyName)
            .ToDictionary(
                group => group.Key,
                group => group.Select(failure => failure.ErrorMessage).ToArray()
            );
}
