using Api.Contracts;
using Application.Currencies.Commands.CreateCurrency;
using Application.Currencies.Queries.GetCurrencies;
using Application.CurrencyConversion;
using MediatR;

namespace Api.Endpoints;

public static class CurrencyEndpoints
{
    public static RouteGroupBuilder MapCurrencyEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet(
            "/currencies",
            async (IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetCurrenciesQuery(), cancellationToken))
        );

        group.MapPost(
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
        );

        group.MapPost(
            "/currency/convert",
            async (ConvertRequest body, IMediator mediator, CancellationToken cancellationToken) =>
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
        );

        return group;
    }
}
