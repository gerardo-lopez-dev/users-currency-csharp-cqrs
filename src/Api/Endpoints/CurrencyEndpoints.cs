using Api.Contracts;
using Application.Currencies;
using Application.Currencies.Commands.CreateCurrency;
using Application.Currencies.Queries.GetCurrencies;
using Application.CurrencyConversion;
using MediatR;

namespace Api.Endpoints;

public static class CurrencyEndpoints
{
    public static RouteGroupBuilder MapCurrencyEndpoints(this RouteGroupBuilder group)
    {
        group
            .MapGet(
                "/currencies",
                async (IMediator mediator, CancellationToken cancellationToken) =>
                    Results.Ok(await mediator.Send(new GetCurrenciesQuery(), cancellationToken))
            )
            .Produces<IReadOnlyList<CurrencyDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .WithName("GetCurrencies")
            .WithSummary("Lista las monedas y su tasa contra la base.");

        group
            .MapPost(
                "/currencies",
                async (
                    CreateCurrencyRequest body,
                    IMediator mediator,
                    CancellationToken cancellationToken
                ) =>
                {
                    var currency = await mediator.Send(
                        new CreateCurrencyCommand(body.Code, body.Name, body.RateToBase),
                        cancellationToken
                    );

                    return Results.Created("/currencies", currency);
                }
            )
            .Produces<CurrencyDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .WithName("CreateCurrency")
            .WithSummary("Crea una moneda; el código es único.");

        group
            .MapPost(
                "/currency/convert",
                async (
                    ConvertRequest body,
                    IMediator mediator,
                    CancellationToken cancellationToken
                ) =>
                    Results.Ok(
                        await mediator.Send(
                            new ConvertCurrencyQuery(
                                body.FromCurrencyCode,
                                body.ToCurrencyCode,
                                body.Amount
                            ),
                            cancellationToken
                        )
                    )
            )
            .Produces<ConvertCurrencyResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithName("ConvertCurrency")
            .WithSummary("Convierte un monto entre dos monedas.");

        return group;
    }
}
