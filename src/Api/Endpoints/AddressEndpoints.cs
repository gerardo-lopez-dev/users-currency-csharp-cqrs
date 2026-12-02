using Api.Contracts;
using Application.Addresses;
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
        group
            .MapGet(
                "/users/{userId:int}/addresses",
                async (int userId, IMediator mediator, CancellationToken cancellationToken) =>
                    Results.Ok(
                        await mediator.Send(new GetAddressesByUserQuery(userId), cancellationToken)
                    )
            )
            .Produces<IReadOnlyList<AddressDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithName("GetAddressesByUser")
            .WithSummary("Lista las direcciones de un usuario.");

        group
            .MapPost(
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
            )
            .Produces<AddressDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithName("CreateAddress")
            .WithSummary("Agrega una dirección a un usuario existente.");

        group
            .MapPut(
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
            )
            .Produces<AddressDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithName("UpdateAddress")
            .WithSummary("Actualiza los datos de una dirección.");

        group
            .MapDelete(
                "/addresses/{id:int}",
                async (int id, IMediator mediator, CancellationToken cancellationToken) =>
                {
                    await mediator.Send(new DeleteAddressCommand(id), cancellationToken);

                    return Results.NoContent();
                }
            )
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithName("DeleteAddress")
            .WithSummary("Borra una dirección.");

        return group;
    }
}
