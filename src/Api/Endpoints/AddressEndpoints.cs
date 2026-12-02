using Api.Contracts;
using Application.Addresses.Commands.CreateAddress;
using Application.Addresses.Commands.DeleteAddress;
using Application.Addresses.Commands.UpdateAddress;
using Application.Addresses.Queries.GetAddressesByUser;
using MediatR;

namespace Api.Endpoints;

public static class AddressEndpoints
{
    public static RouteGroupBuilder MapAddressEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet(
            "/users/{userId:int}/addresses",
            async (int userId, IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(
                    await mediator.Send(new GetAddressesByUserQuery(userId), cancellationToken)
                )
        );

        group.MapPost(
            "/users/{userId:int}/addresses",
            async (
                int userId,
                CreateAddressRequest body,
                IMediator mediator,
                CancellationToken cancellationToken
            ) =>
            {
                var address = await mediator.Send(
                    new CreateAddressCommand(
                        userId,
                        body.Street,
                        body.City,
                        body.Country,
                        body.ZipCode
                    ),
                    cancellationToken
                );

                return Results.Created($"/users/{userId}/addresses", address);
            }
        );

        group.MapPut(
            "/addresses/{id:int}",
            async (
                int id,
                UpdateAddressRequest body,
                IMediator mediator,
                CancellationToken cancellationToken
            ) =>
                Results.Ok(
                    await mediator.Send(
                        new UpdateAddressCommand(
                            id,
                            body.Street,
                            body.City,
                            body.Country,
                            body.ZipCode
                        ),
                        cancellationToken
                    )
                )
        );

        group.MapDelete(
            "/addresses/{id:int}",
            async (int id, IMediator mediator, CancellationToken cancellationToken) =>
            {
                await mediator.Send(new DeleteAddressCommand(id), cancellationToken);

                return Results.NoContent();
            }
        );

        return group;
    }
}
