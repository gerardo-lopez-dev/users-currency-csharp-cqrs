using Api.Contracts;
using Application.Users;
using Application.Users.Commands.BulkCreateUsers;
using Application.Users.Commands.CreateUser;
using Application.Users.Commands.DeleteUser;
using Application.Users.Commands.UpdateUser;
using Application.Users.Queries.GetUserById;
using Application.Users.Queries.GetUsers;
using MediatR;

namespace Api.Endpoints;

public static class UserEndpoints
{
    public static RouteGroupBuilder MapUserEndpoints(this RouteGroupBuilder group)
    {
        group
            .MapGet(
                "/users",
                async (bool? isActive, IMediator mediator, CancellationToken cancellationToken) =>
                    Results.Ok(await mediator.Send(new GetUsersQuery(isActive), cancellationToken))
            )
            .Produces<IReadOnlyList<UserDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .WithName("GetUsers")
            .WithSummary("Lista los usuarios, con filtro opcional por estado.");

        group
            .MapPost(
                "/users",
                async (
                    CreateUserRequest body,
                    IMediator mediator,
                    CancellationToken cancellationToken
                ) =>
                {
                    var user = await mediator.Send(
                        new CreateUserCommand(body.Name, body.Email, body.Password),
                        cancellationToken
                    );

                    return Results.Created($"/users/{user.Id}", user);
                }
            )
            .Produces<UserDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .WithName("CreateUser")
            .WithSummary("Crea un usuario; el email es único.");

        group
            .MapGet(
                "/users/{id:int}",
                async (int id, IMediator mediator, CancellationToken cancellationToken) =>
                {
                    var user = await mediator.Send(new GetUserByIdQuery(id), cancellationToken);

                    return user is null
                        ? Results.Problem(
                            statusCode: StatusCodes.Status404NotFound,
                            title: "Not Found",
                            detail: $"No existe el usuario {id}."
                        )
                        : Results.Ok(user);
                }
            )
            .Produces<UserDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithName("GetUserById")
            .WithSummary("Devuelve un usuario por id.");

        group
            .MapPut(
                "/users/{id:int}",
                async (
                    int id,
                    UpdateUserRequest body,
                    IMediator mediator,
                    CancellationToken cancellationToken
                ) =>
                {
                    var user = await mediator.Send(
                        new UpdateUserCommand(id, body.Name, body.Email, body.IsActive),
                        cancellationToken
                    );

                    return Results.Ok(user);
                }
            )
            .Produces<UserDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .WithName("UpdateUser")
            .WithSummary("Reemplaza los datos de un usuario; el email es único.");

        group
            .MapPost(
                "/users/bulk",
                async (
                    BulkCreateUsersRequest body,
                    IMediator mediator,
                    CancellationToken cancellationToken
                ) =>
                {
                    var items = (body.Users ?? [])
                        .Select(user => new BulkUserItem(user.Name, user.Email, user.Password))
                        .ToList();

                    var result = await mediator.Send(
                        new BulkCreateUsersCommand(items),
                        cancellationToken
                    );

                    return Results.Ok(result);
                }
            )
            .RequireRateLimiting("bulk")
            .Produces<BulkCreateUsersResult>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("BulkCreateUsers")
            .WithSummary("Carga usuarios en lote y devuelve el resultado por ítem.");

        group
            .MapDelete(
                "/users/{id:int}",
                async (int id, IMediator mediator, CancellationToken cancellationToken) =>
                {
                    await mediator.Send(new DeleteUserCommand(id), cancellationToken);

                    return Results.NoContent();
                }
            )
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithName("DeleteUser")
            .WithSummary("Borra el usuario y sus direcciones.");

        return group;
    }
}
